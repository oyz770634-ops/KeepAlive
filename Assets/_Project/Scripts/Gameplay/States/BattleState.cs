using KeepAlive.Framework;
using KeepAlive.Framework.Scene;
using KeepAlive.Framework.UI;
using KeepAlive.Gameplay.Battle.Entities;
using KeepAlive.Gameplay.Battle.Event;
using KeepAlive.Gameplay.Battle.UI;
using ResourcesWork;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Analytics;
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
        public async Task OnEnterAsync(CancellationToken ct = default)
        {

            Logger.Info("BattleState", "进入战斗状态，开始加载战斗场景");
            // 监听 BattleManager 发来的游戏结束信号
            EventBus.Subscribe<GameOverEvent>(OnGameOver);
            //EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
            // 不需要打开任何 Loading UI！
            // 此时 SceneLoader 会发出 EventBus 事件，常驻的 TransitionCanvas 会自动收到并变黑

            // 2. 调用场景加载器 (自动清理旧模块和资源)
            bool success = await SceneLoader.Instance.LoadSceneAsync("BattleScene");

            if (success)
            {
                // 2. 异步加载玩家预制体 (Key 必须和 Addressables 里的一致)
                var handle = await ResourceManager.LoadAssetAsync<GameObject>("PlayerEntity");
                if (handle != null && handle.Asset != null)
                {
                    _playerPrefabHandle = handle; // 缓存句柄防泄漏

                    // 3. 寻找出生点
                    Vector3 spawnPos = Vector3.zero;
                    GameObject spawnPointObj = GameObject.Find("PlayerSpawnPoint");

                    if (spawnPointObj != null)
                    {
                        spawnPos = spawnPointObj.transform.position;
                    }
                    else
                    {
                        Logger.Warning("BattleState", "场景中没有找到 PlayerSpawnPoint，默认在 (0,0) 生成");
                    }

                    // 4. 实例化玩家
                    _playerInstance = Object.Instantiate(handle.Asset, spawnPos, Quaternion.identity);
                    _playerInstance.name = "LocalPlayer"; // 改个名方便在 Hierarchy 里看

                    Logger.Info("BattleState", $"玩家已生成于坐标: {spawnPos}");

                    await UIManager.Instance.OpenUIAsync<BattleHUD>("UI_BattleHUD", UILayer.HUD);
                }
                else
                {
                    Logger.Error("BattleState", "战斗场景加载失败！");
                }
            }
        }

        public void OnUpdate() { }

        public async Task OnExitAsync(CancellationToken ct = default)
        {
            Logger.Info("BattleState", "退出战斗状态");
            //EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Unsubscribe<GameOverEvent>(OnGameOver);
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
            // 这里可以清理战斗内的 UI、对象池等
            await Task.CompletedTask;
        }
        private void OnPlayerDied(PlayerDiedEvent evt)
        {
            float survivalTime = Time.time - _battleStartTime;
            Logger.Info("BattleState", $"玩家死亡，存活时间: {survivalTime} 秒");

            // 切到结算状态
            _ = GameFlowManager.Instance.ChangeStateAsync(new ResultState(survivalTime));
        }


        // 核心回调：收到结算指令，切换状态
        private void OnGameOver(GameOverEvent evt)
        {
            Logger.Info("BattleState", $"收到游戏结束通知，存活时间：{evt.SurvivalTime}");
            // 切到结算状态，把存活时间传过去
            _ = GameFlowManager.Instance.ChangeStateAsync(new ResultState(evt.SurvivalTime));
        }
    }
}
