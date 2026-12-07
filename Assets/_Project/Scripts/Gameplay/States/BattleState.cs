using KeepAlive.Framework;
using KeepAlive.Framework.Scene;
using KeepAlive.Framework.UI;
using KeepAlive.Gameplay.Battle;
using KeepAlive.Gameplay.Battle.Event;
using KeepAlive.Gameplay.Battle.UI;
using KeepAlive.Gameplay.Controllers;
using KeepAlive.Gameplay.Data;
using KeepAlive.Gameplay.Events.UI;
using KeepAlive.Gameplay.NetGame.Client;
using KeepAlive.Gameplay.Save;
using ResourcesWork;
using System.Threading;
using System.Threading.Tasks;
using Unity.VisualScripting;
using UnityEngine;
using EventBus = KeepAlive.Core.EventBus;
using IState = KeepAlive.Framework.FSM.IState;
using Logger = KeepAlive.Core.Logger;

namespace KeepAlive.Gameplay.States
{
    public class BattleState : IState
    {


        // 用来记录加载出来的玩家预制体句柄，切场景时需要释放
        private IResourceHandle _playerPrefabHandle;
        private GameObject _playerInstance;
        private float _battleStartTime;
        /// <summary>死亡后延迟进入结算，给死亡表现留时间</summary>
        private const float DeathDelay = 2f;
        private bool _playerDead;
        private float _playerDeadAt;

        /// <summary>
        /// 场景切换由BattleState的OnEnterAsync触发，那么是否应该也由其切换呢？
        /// </summary>
        /// <param name="ct"></param>
        /// <returns></returns>
        public async Task OnEnterAsync(CancellationToken ct = default)
        {

            Logger.Info("BattleState", "进入战斗状态，开始加载战斗场景");
           
            _playerDead = false;
            // 监听 BattleManager 发来的游戏结束信号
            //EventBus.Subscribe<GameOverEvent>(OnGameOver);
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
          
            EventBus.Subscribe<LevelCompletedEvent>(OnLevelCompleted);
            // 不需要打开任何 Loading UI！
            // 此时 SceneLoader 会发出 EventBus 事件，常驻的 TransitionCanvas 会自动收到并变黑

            EventBus.Subscribe<RoomClosedEvent>(OnRoomClosed);

            // 调用场景加载器 (自动清理旧模块和资源)
            bool success = await SceneLoader.Instance.LoadSceneAsync("BattleScene");
            if (!success)
            {
                Logger.Error("BattleState", "战斗场景加载失败！");
                return;
            }
            // 异步加载玩家预制体 (Key 必须和 Addressables 里的一致)
            var handle = await ResourceManager.LoadAssetAsync<GameObject>("PlayerEntity");
            if (handle == null && handle.Asset == null)
            {
                Logger.Error("BattleState", "玩家预制体加载失败！");
                return;
            }
            _playerPrefabHandle = handle; // 缓存句柄防泄漏

            // 寻找出生点
            Vector3 spawnPos = Vector3.zero;
            GameObject spawnPointObj = GameObject.Find("PlayerSpawnPoint");
            if (spawnPointObj != null)
                spawnPos = spawnPointObj.transform.position;
            else
                Logger.Warning("BattleState", "场景中没有找到 PlayerSpawnPoint，默认在 (0,0) 生成");
            // 实例化玩家
            _playerInstance = Object.Instantiate(handle.Asset, spawnPos, Quaternion.identity);
            // 读档恢复（玩家生成后、场景内容就绪时）
            if (PlayerSession.CurrentSave != null)
                SaveSystem.Apply(PlayerSession.CurrentSave);
            // ← 新增：相机绑定本地玩家并立即对齐
            var cameraFollow = Object.FindFirstObjectByType<CameraFollowSystem>();
            if (cameraFollow != null)
            {
                cameraFollow.SetTarget(_playerInstance.transform);
                cameraFollow.SnapToTarget();
            }
            _playerInstance.name = "LocalPlayer"; // 改个名方便在 Hierarchy 里看
            _battleStartTime = Time.time;              // 每局重置
                                                       // var follow = FindFirstObjectByType<CameraFollow>();
         
            Logger.Info("BattleState", $"玩家已生成于坐标: {spawnPos}");

            await UIManager.Instance.OpenUIAsync<BattleHUD>("UI_BattleHUD", UILayer.HUD);
            // 联机：通知服务器"我进场景了"，让服务器发现有玩家
            if (NetworkController.Instance != null && NetworkController.Instance.IsMultiplayer)
            {
                NetworkPlayerView.ClearAll();      // 清上一场景残留
                NetworkController.Instance.SendSceneReady();
            }
        }

        public void OnUpdate()
        {
            if (!_playerDead) return;
            if (GameFlowManager.Instance.IsTransitioning) return;
            if (Time.time - _playerDeadAt < DeathDelay) return;

            _playerDead = false;                        // 防重入
            float survivalTime = Time.time - _battleStartTime;
            _ = GameFlowManager.Instance.ChangeStateAsync(new ResultState(survivalTime));
        }

        public async Task OnExitAsync(CancellationToken ct = default)
        {
            Logger.Info("BattleState", "退出战斗状态");
           
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Unsubscribe<LevelCompletedEvent>(OnLevelCompleted);
            EventBus.Unsubscribe<RoomClosedEvent>(OnRoomClosed);

            _playerDead = false;

            // 对称原则：本状态打开的 UI 由本状态关闭
            UIManager.Instance?.CloseUI("UI_BattleHUD", destroy: true);
            //兜底关闭背包
            UIManager.Instance?.CloseUI("UI_BackpackPanel", destroy: true);
            //EventBus.Unsubscribe<GameOverEvent>(OnGameOver);

            // 正常退出时存档（死亡已把 SlotIndex 置 -1，此处会跳过）
            if (PlayerSession.SlotIndex >= 0 && _playerInstance != null && !_playerDead)
            {
                var data = new SaveData { PlayTime = Time.time - _battleStartTime };
                SaveSystem.CaptureInto(data);
                await SaveManager.SaveAsync(PlayerSession.SlotIndex, data);

                // 更新槽位元数据（列表显示）
                SaveManager.SaveMetaData(PlayerSession.SlotIndex, new SaveSlotMetaData
                {
                    SlotIndex = PlayerSession.SlotIndex,
                    HasData = true,
                    CharacterName = PlayerSession.CharacterName,
                    CharacterId = PlayerSession.CharacterId,
                    SurvivalDays = Mathf.FloorToInt((Time.time - _battleStartTime) / 86400f) + 1,
                    LastSaveTime = System.DateTime.Now.ToString("yyyy/MM/dd HH:mm"),
                });

                Logger.Info("BattleState", $"已存档到槽位 {PlayerSession.SlotIndex}");
            }

            // 销毁玩家实例
            if (_playerInstance != null)
            {
                Object.Destroy(_playerInstance);
                _playerInstance = null;
            }

            // 释放资源句柄（非常重要，防止内存泄漏）
            if (_playerPrefabHandle != null)
            {
                _playerPrefabHandle.Dispose();
                _playerPrefabHandle = null;
            }

            if (NetworkController.Instance != null && NetworkController.Instance.IsMultiplayer)
                NetworkController.Instance.StopNetwork();

            // 这里可以清理战斗内的 UI、对象池等
            await Task.CompletedTask;
        }

        /// <summary>
        /// 玩家死亡时被触发，通过PlayerStatys触发
        /// 内部的Update自动走恢复逻辑，并延迟触发ResultState
        /// </summary>
        /// <param name="evt"></param>
        private void OnPlayerDied(PlayerDiedEvent evt)
        {
            if (_playerDead) return;
            _playerDead = true;
            _playerDeadAt = Time.time;

            // 死亡删档：清掉当前槽位，防止退出时又自动存回
            if (PlayerSession.SlotIndex >= 0)
            {
                SaveManager.DeleteSave(PlayerSession.SlotIndex);
                PlayerSession.SlotIndex = -1;
                PlayerSession.CurrentSave = null;
                Logger.Info("BattleState", "玩家死亡，已删除存档");
            }
        }

        private void OnLevelCompleted(LevelCompletedEvent evt)
        {
            if (_playerDead) return;

            float survivalTime = Time.time - _battleStartTime;
            _ = GameFlowManager.Instance.ChangeStateAsync(new ResultState(survivalTime));
        }

        /// <summary>房间关闭（主机退出/断线）→ 回主菜单。上游：NetworkController；下游：GameFlowManager</summary>
        private void OnRoomClosed(RoomClosedEvent evt)
        {
            Logger.Warning("BattleState", $"房间关闭: {evt.Reason}");
            _ = GameFlowManager.Instance.ChangeStateAsync(new MainMenuState());
        }

    }
}
