using KeepAlive.Core;
using KeepAlive.Framework.UI;
using KeepAlive.Gameplay.Controllers;
using KeepAlive.Gameplay.Events.UI;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Logger = KeepAlive.Core.Logger;

namespace KeepAlive.Gameplay.UI
{
    public class RoomUI : UIBase
    {
        [Header("顶部信息")]
        [SerializeField] private TextMeshProUGUI _txtTitle;
        [SerializeField] private TextMeshProUGUI _txtIPInfo;

        [Header("角色信息 (请按1-4顺序拖入)")]
        [SerializeField] private Image[] _playerIcons = new Image[4];
        [SerializeField] private Image[] _hostIcons = new Image[4];
        [SerializeField] private TextMeshProUGUI[] _playerNames = new TextMeshProUGUI[4];

        [Header("底部按钮")]
        [SerializeField] private Button _btnStartGame;
        [SerializeField] private Button _btnLeave;

        [Header("头像配置")]
        [SerializeField] private Sprite[] _characterIcons;

        public override void OnInit()
        {
            if (_btnStartGame != null) _btnStartGame.onClick.AddListener(OnClickStartGame);
            if (_btnLeave != null) _btnLeave.onClick.AddListener(OnClickLeave);
        }
        public override void OnShow()
        {
            if (_btnStartGame != null) _btnStartGame.interactable = true;
            if (_btnLeave != null) _btnLeave.interactable = true;
            EventBus.Subscribe<RoomDataUpdatedEvent>(OnRoomDataUpdated);

            // 核心修复：主动向网络层要一次最新数据（补上刚刚错过的广播）
            var cachedData = NetworkController.Instance.LatestRoomData;
            if (cachedData != null && cachedData.Count > 0)
            {
                Logger.Info("RoomUI", $"主动向网络更新房间数据");
                OnRoomDataUpdated(new RoomDataUpdatedEvent { Players = cachedData });
            }

        }
        public override void OnHide()
        {
            // 隐藏时取消监听
            EventBus.Unsubscribe<RoomDataUpdatedEvent>(OnRoomDataUpdated);
        }
        public void SetupAsHost(string ip, int port)
        {
            if (_txtTitle != null) _txtTitle.text = "Room Has Been Created. Waiting For Players...";
            if (_txtIPInfo != null)
            {
                _txtIPInfo.text = $"IP: {ip}   Port: {port}";
                _txtIPInfo.gameObject.SetActive(true);
            }
            if (_btnStartGame != null) _btnStartGame.gameObject.SetActive(true);
        }

        public void SetupAsClient()
        {
            if (_txtTitle != null) _txtTitle.text = "Joined The Room. Waiting For Start...";
            if (_txtIPInfo != null) _txtIPInfo.gameObject.SetActive(false);
            if (_btnStartGame != null) _btnStartGame.gameObject.SetActive(false);
        }

        private void OnClickStartGame()
        {
            Logger.Info("UI", "房主点击了开始游戏");
            _btnStartGame.interactable = false;
            EventBus.Publish(new RequestStartGameEvent());
        }

        private void OnClickLeave()
        {
            Logger.Info("RoomUI", "点击了离开房间");
            _btnLeave.interactable = false;
            EventBus.Publish(new LeaveRoomEvent());
            
        }
        /// <summary>
        /// 这里由NetworkController的OnClientReceiveRoomState发布调用
        /// </summary>
        /// <param name="evt"></param>
        private void OnRoomDataUpdated(RoomDataUpdatedEvent evt)
        {
            Logger.Info("RoomUI", $"[{Time.realtimeSinceStartup}] RoomUI 收到了 RoomDataUpdatedEvent");
            // 收到数据，自己刷新自己
            UpdateRoomSlots(evt.Players);
        }

        /// <summary>
        /// 刷新 UI（按 SlotIndex 填充，支持乱序、支持动态人数）
        /// </summary>
        public void UpdateRoomSlots(List<PlayerUIData> players)
        {
            // 1. 先清理所有坑位
            for (int i = 0; i < 4; i++)
            {
                if (i < _playerIcons.Length && _playerIcons[i] != null) _playerIcons[i].gameObject.SetActive(false);
                if (i < _playerNames.Length && _playerNames[i] != null) _playerNames[i].gameObject.SetActive(false);
                if (i < _hostIcons.Length && _hostIcons[i] != null) _hostIcons[i].gameObject.SetActive(false);
            }

            // 2. 填充实际存在的数据
            foreach (var p in players)
            {
                int slot = p.SlotIndex;
                if (slot < 0 || slot >= 4) continue;

                if (slot < _playerIcons.Length && _playerIcons[slot] != null)
                {
                    _playerIcons[slot].gameObject.SetActive(true);
                    int iconIndex = p.CharacterId - 1;
                    //这里事实上是将头像数据和玩家位置信息分离，头像数据是映射的
                    if (_characterIcons != null && iconIndex >= 0 && iconIndex < _characterIcons.Length)
                    {
                        _playerIcons[slot].sprite = _characterIcons[iconIndex];
                    }
                }
                //这里是设置名字同时还标注了本机位置
                if (slot < _playerNames.Length && _playerNames[slot] != null)
                {
                    _playerNames[slot].gameObject.SetActive(true);
                    _playerNames[slot].text = p.IsMine ? $"{p.CharacterName} (You)" : p.CharacterName;
                }
                //主机玩家会显示标记
                if (slot < _hostIcons.Length && _hostIcons[slot] != null)
                {
                    _hostIcons[slot].gameObject.SetActive(p.IsHost);
                }
            }
        }

    }
}