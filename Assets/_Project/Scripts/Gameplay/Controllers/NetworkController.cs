using KeepAlive.Core;
using KeepAlive.Framework.Pool;
using KeepAlive.Framework.UI;
using KeepAlive.Gameplay.Battle;
using KeepAlive.Gameplay.Battle.Data.Item;
using KeepAlive.Gameplay.Battle.Entities;
using KeepAlive.Gameplay.Battle.Entities.Player;
using KeepAlive.Gameplay.Battle.Event;
using KeepAlive.Gameplay.Data;
using KeepAlive.Gameplay.Events.Net;
using KeepAlive.Gameplay.Events.UI;
using KeepAlive.Gameplay.NetGame.Client;
using KeepAlive.Gameplay.NetGame.Server;
using KeepAlive.Gameplay.Utils;
using Network.Protocol;
using Network.Server;
using Network.Shared;
using Network.Shared.Messages;
using Network.Transport;
using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using EventBus = KeepAlive.Core.EventBus;
using Logger = KeepAlive.Core.Logger;

namespace KeepAlive.Gameplay.Controllers
{
    public class NetworkController : MonoBehaviour
    {
        public static NetworkController Instance { get; private set; }

        private GameServerManager _serverManager;
        private ServerNetworkService _serverNetwork;
        private NetworkService _clientNetwork;
        private ConnectionManager _connectionManager;
      
        private string characterName;
        private int characterId;

        private const int GamePort = 8800;
        private bool _isHost = false;
        private GameServerLoop _gameLoop;
        private GameServer _gameServer;      // ← 新增
        private GameClient _gameClient;      // ← 新增
        // ── 服务端房间数据 (只用 PlayerId 做 Key) ──
        private readonly Dictionary<int, PlayerInfo> _playersByPlayerId = new();
        /// <summary>快照里"自己"的服务器权威位置（供 LocalPlayerSync 纠正）。</summary>
        public static event Action<Vector2> OnSelfSnapshot;

        private bool _quittingToMenu;   // 防重入
        // 缓存字段
        public List<PlayerUIData> LatestRoomData { get; private set; } = new List<PlayerUIData>();
        private int _hostPlayerId = 0;
        public bool IsMultiplayer => _clientNetwork != null;
        /// <summary>是否为主机。上游：EnemySpawnSystem/UI；下游：_isHost</summary>
        public bool IsHost => _isHost;

        [Header("远端敌人")]
        [SerializeField] private GameObject _remoteEnemyPrefab;   // 敌人外观 prefab
        private Transform _enemyRoot;   // 敌人父物体（可选）

        // ── 客户端状态标记 ──
        /// <summary>
        /// 当前在房间的标志
        /// </summary>
        private bool _roomEntered = false;

        private bool _isSpectating;


        [Header("远程玩家表现")]
        [SerializeField] private GameObject _remotePlayerPrefab;

        [Header("物品同步")]
        [SerializeField] private LootItem _lootPrefab;          // 掉落物 prefab（客户端表现用）
        [SerializeField] private ItemConfigDatabaseSO _itemDatabase;   // ItemId → 配置

        private readonly Dictionary<int, LootItem> _localLoot = new();   // lootId → 本地表现

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _enemyRoot = new GameObject("RemoteEnemies").transform;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            StopNetwork();
        }

        // ================== 启动与停止 ==================
        /// <summary>
        /// 开启主机
        /// 由MultiplayerMenuState进入IsHost的Character选择后调用这里的逻辑，表示当前的主机对象
        /// </summary>
        /// <param name="characterName"></param>
        /// <param name="characterId"></param>
        public void StartHost(string characterName, int characterId)
        {
            if (_isHost) return;
            // 每次开启前，强制重置所有内部状态
            //_roomEntered = false;
            //PlayerSession.PlayerId = -1;
            //_playersByPlayerId.Clear();
            //_hostPlayerId = 0;


            _isHost = true;
            this.characterName = characterName;
            this.characterId = characterId;

            Logger.Info("Networkcontroller", "准备启动本地服务器...");

            // 1. 启动 Server
            _serverManager = gameObject.AddComponent<GameServerManager>();
            _serverManager.StartServer(ServerProtocol.Kcp, GamePort, new KcpConfig());

            // 2. 创建服务端协议层
            _serverNetwork = new ServerNetworkService(_serverManager);
            _gameServer = new GameServer(_serverNetwork);                    // 门面

            // 2.5 启动服务器游戏循环（游戏同步）
            _gameLoop = GetComponent<GameServerLoop>();
            if (_gameLoop == null)
                Debug.LogError("[NetworkController] 缺少 GameServerLoop 组件！");
            else
                _gameLoop.Init(_gameServer, _serverManager);
            
            RegisterServerHandlers();
            // 3. 启动本地客户端去连接 Server
            var channelConfig = new ChannelConfig { Host = "127.0.0.1", Port = GamePort };
            var kcpConfig = new KcpConfig();
            var factory = new Func<IClientChannel>(() => new KcpClient(kcpConfig));
             _connectionManager = new ConnectionManager(channelConfig, factory);
            _clientNetwork = new NetworkService(_connectionManager);
            _gameClient = new GameClient(_clientNetwork);   // ← 加：Host 也是客户端
            RegisterGameClientHandlers();                   // ← 加：订阅门面事件
            RegisterClientHandlers();
            Logger.Info("NetworkController_Host", "Host客户端开始Connect");
            _clientNetwork.Connect("127.0.0.1", GamePort);
        }

        /// <summary>
        /// 开启客户端
        /// 由MultiplayerMenuState进入JoinRoom后NotHost的Character选择后调用这里的逻辑，表示当前的客户端对象
        /// </summary>
        /// <param name="host"></param>
        /// <param name="port"></param>
        /// <param name="name"></param>
        /// <param name="charId"></param>
        public void StartClient(string host, int port, string name, int charId)
        {
            if (_clientNetwork != null) return;

            //同上，强制重置
            //_roomEntered = false;
            //PlayerSession.PlayerId = -1;

            this.characterName = name;
            this.characterId = charId;
            _isHost = false;

            Logger.Info("Networkcontroller", $"尝试连接到房主: {host}:{port}...");

            var channelConfig = new ChannelConfig { Host = host, Port = port };
            var kcpConfig = new KcpConfig();
            var factory = new Func<IClientChannel>(() => new KcpClient(kcpConfig));
            _connectionManager = new ConnectionManager(channelConfig, factory);
            _clientNetwork = new NetworkService(_connectionManager);
            _gameClient = new GameClient(_clientNetwork);   // 门面
            RegisterGameClientHandlers();                   // 订阅门面事件
            RegisterClientHandlers();
            //事实上这里走的是重新连接的逻辑，要看报的错是否属于无法走重连的情况
            _clientNetwork.Connect(host, port);
        }
        /// <summary>
        /// 服务端进行相关状态监听，这里主要监听的就是客户端加入房间的请求，并回复给客户端数据
        /// </summary>
        private void RegisterServerHandlers()
        {
            //这里应该是我向服务模块注册委托，如果收到消息就执行OnServerReceiveEnterRoom方法并且会给我的方法提供参数
            _serverNetwork.RegisterHandler<C2S_EnterRoomMsg>((int)MsgId.C2S_EnterRoom, OnServerReceiveEnterRoom);
            _serverNetwork.RegisterHandler<C2S_LeaveRoomMsg>((int)MsgId.C2S_LeaveRoom, OnServerReceiveLeaveRoom);
            _serverNetwork.RegisterHandler<C2S_StartGameMsg>((int)MsgId.C2S_StartGame, OnServerReceiveStartGame);
            _serverManager.OnSessionDisconnected += OnServerSessionDisconnected;
           
        }

        /// <summary>
        /// 客户端进行相关状态监听，这里监听了首次连接成功的事件
        /// 在Connct成功后会发送请求加入的消息给服务端
        /// 并且监听了，服务端的回复消息，并且通过这个回复消息会调用真正的RoomUI跳转逻辑
        /// </summary>
        private void RegisterClientHandlers()
        {
            _connectionManager.OnReconnected += OnClientReconnected;
            //用于注册收到什么类型的消息后 监听消息并调用方法 其中泛型是具体的消息数据
            _clientNetwork.RegisterHandler<S2C_RoomStateMsg>((int)MsgId.S2C_RoomState, OnClientReceiveRoomState);
            _clientNetwork.RegisterHandler<S2C_RoomClosedMsg>((int)MsgId.S2C_RoomClosed, OnClientReceiveRoomClosed);
            _clientNetwork.RegisterHandler<S2C_StartGameMsg>((int)MsgId.S2C_StartGame, OnClientReceiveStartGame);
            _clientNetwork.OnConnected += OnClientConnected;
            _clientNetwork.OnConnectFailed += OnClientConnectFailed;
            _clientNetwork.OnDisconnected += OnClientDisconnected;
           
        }
        /// <summary>订阅客户端游戏门面事件（不碰 MsgId/消息类）。上游：StartClient；下游：NetworkPlayerView</summary>
        private void RegisterGameClientHandlers()
        {
            _gameClient.OnPlayerSpawned += (playerId, pos) =>
            {
                //Logger.Error("Net", $"收到 Spawn: playerId={playerId}, 自己={PlayerSession.PlayerId}, 跳过={playerId == PlayerSession.PlayerId}");
                if (playerId == PlayerSession.PlayerId) return;   // 跳过自己
                NetworkPlayerView.Spawn(playerId, pos, _remotePlayerPrefab);
            };

            _gameClient.OnPlayerDespawned += playerId =>
                NetworkPlayerView.Despawn(playerId);
          
            _gameClient.OnSnapshot += snapshots =>
            {
                NetworkPlayerView.ApplySnapshot(snapshots);

                foreach (var s in snapshots)
                {
                    if (s.PlayerId == PlayerSession.PlayerId)
                    {
                        OnSelfSnapshot?.Invoke(s.Position);

                        // 同步服务器血量到本地显示（不触发死亡）
                        var status = FindFirstObjectByType<PlayerStatus>();
                        if (status != null)
                        {
                            status.SyncHealth(s.Health);
                            status.SyncState(s.State);
                            status.SyncSurvival(s.Hunger, s.Thirst, s.Temperature, s.IsBleeding);
                        }
                        break;
                    }
                }
            };

            _gameClient.OnDamage += (attackerId, targetId, damage, pos) =>
            {
                // 联机：血量由服务器权威，不本地扣血（本地扣血会触发单机死亡退出）
                // 这里只做命中反馈（飘字/受击表现，后续加）
                // 血量由快照 SyncHealth 同步，这里只做命中反馈（可选）
                //Logger.Error("Net", "主机玩家受到伤害");
            };

            // OnDeath 改成：真死才触发退出（倒地不触发）
            _gameClient.OnDeath += (playerId) =>
            {
                if (playerId == PlayerSession.PlayerId)
                {
                    if (IsMultiplayer)
                        ShowDeathChoice();          // ← 联机：弹选择
                    else
                    {
                        var status = FindFirstObjectByType<PlayerStatus>();
                        if (status != null)
                            status.TakeDamage(9999f, Vector2.zero);   // 单机：直接退出
                    }
                }
                else
                {
                    NetworkPlayerView.Despawn(playerId);   // 远端真死 → 移除表现
                }
            };

            _gameClient.OnDowned += (playerId) =>
            {
                if (playerId == PlayerSession.PlayerId)
                    LocalPlayerSync.Instance?.EnterDowned();
            };

            _gameClient.OnRevived += (playerId, rescuerId) =>
            {
                if (playerId == PlayerSession.PlayerId)
                    LocalPlayerSync.Instance?.ExitDowned();
            };

            _gameClient.OnAttackAnim += (playerId, aim, isMelee) =>
            {
                if (playerId == PlayerSession.PlayerId) return;   // 自己已本地播
                NetworkPlayerView.PlayAttack(playerId, aim, isMelee);
            };

            _gameClient.OnEnemySnapshot += enemies =>
            {
                if (IsHost) return;   // ← 主机：本地已有敌人实体，不重复生成

                NetworkEnemyView.ApplySnapshot(enemies, _remoteEnemyPrefab, _enemyRoot);
            };

            _gameClient.OnLootSpawn += (lootId, itemId, amount, pos) =>
            {
                if (_localLoot.ContainsKey(lootId)) return;   // 已有 → 跳过

                var config = _itemDatabase != null ? _itemDatabase.GetById(itemId) : null;
                if (config == null)
                {
                    Logger.Warning("Net", $"LootSpawn: 找不到物品配置 {itemId}");
                    return;
                }

                var loot = PoolManager.Instance != null
                    ? PoolManager.Instance.Spawn(_lootPrefab, 5)
                    : Instantiate(_lootPrefab);

                if (loot == null) return;

                loot.transform.position = pos;
                loot.Setup(config, _lootPrefab, amount);
                loot.SetNetworkId(lootId);   // ← 设置网络 ID（拾取时发给服务器）

                _localLoot[lootId] = loot;
            };

            _gameClient.OnChestSearched += chestId =>
            {
                var searchables = FindObjectsByType<Searchable>(FindObjectsSortMode.None);
                foreach (var s in searchables)
                {
                    if (s.BuildChestKey() == chestId)
                    {
                        s.SetSearched(true);
                        break;
                    }
                }
            };

            _gameClient.OnLootDespawn += lootId =>
            {
                if (!_localLoot.TryGetValue(lootId, out var loot)) return;

                _localLoot.Remove(lootId);
                if (loot == null) return;

                if (PoolManager.Instance != null)
                    PoolManager.Instance.Despawn(_lootPrefab, loot);
                else
                    Destroy(loot.gameObject);
            };

            _gameClient.OnGameOver += () =>
            {
                _isSpectating = false;
                EventBus.Publish(new PlayerDiedEvent());   // → ResultState → 主菜单
            };
        }

        public void StopNetwork()
        {
            if (_connectionManager != null)
            {
                _connectionManager.OnReconnected -= OnClientReconnected; // 记得退订
                _connectionManager = null;
            }

            _serverNetwork?.Dispose();
            _serverNetwork = null;

            _clientNetwork?.Close();
            _clientNetwork = null;
            _gameServer = null;
            _gameClient = null;
            _gameLoop = null;
            if (_serverManager != null)
            {
                _serverManager.StopServer();
                Destroy(_serverManager);
                _serverManager = null;
            }

            _isHost = false;
            _playersByPlayerId.Clear();
            _hostPlayerId = 0;
            _roomEntered = false;
            PlayerSession.PlayerId = -1;
        }

        // ================== 服务端逻辑 ==================
        /// <summary>
        /// 服务端接收到客户端消息后调用此方法
        /// 由底层传入参数
        /// </summary>
        /// <param name="session"></param>
        /// <param name="req"></param>
        private void OnServerReceiveEnterRoom(ServerSession session, C2S_EnterRoomMsg req)
        {
            Logger.Warning("NetworkController", $"玩家{session.PlayerId}加入房间，准备分配位置");
            // 重入更新，通过 _playersByPlayerId.TryGetValue 检查该玩家（session.PlayerId）是否已经在房间里。
            if (_playersByPlayerId.TryGetValue(session.PlayerId, out var existing))
            {
                existing.CharacterName = req.CharacterName;
                existing.CharacterId = req.CharacterId;
                BroadcastRoomState();
                return;
            }
            //分配坑位调用 FindFreeSlot() 寻找一个空位置。
            //如果返回 - 1，说明房间满了（最大4人），记录警告日志并拒绝该玩家进入。
            int freeSlot = FindFreeSlot();
            if (freeSlot == -1)
            {
                Logger.Warning("Network", $"房间已满，拒绝玩家 {session.PlayerId}");
                return;
            }
            //如果当前房间还没有房主（0表示无），那么第一个进来的人自动成为房主。
            if (_hostPlayerId == 0) _hostPlayerId = session.PlayerId;
            //加入房间并广播
            _playersByPlayerId[session.PlayerId] = new PlayerInfo
            {
                PlayerId = session.PlayerId,
                CharacterName = req.CharacterName,
                CharacterId = req.CharacterId,
                SlotIndex = freeSlot,
                IsHost = (session.PlayerId == _hostPlayerId)
            };
            Logger.Warning("NetworkController", $"玩家{session.PlayerId}加入房间，房间内位置为{freeSlot}");
            BroadcastRoomState();
        }
        /// <summary>
        /// 服务端被动接收到某个玩家退出后广播
        /// </summary>
        /// <param name="session"></param>
        /// <param name="req"></param>
        private void OnServerReceiveLeaveRoom(ServerSession session, C2S_LeaveRoomMsg req)
        {
            if (_playersByPlayerId.Remove(session.PlayerId))
            {
                Logger.Info("Networkcontroller", $"玩家 {session.PlayerId} 主动退房");
                BroadcastRoomState();
            }
        }
        /// <summary>
        /// 服务端接收host客户端的start请求并广播
        /// </summary>
        /// <param name="session"></param>
        /// <param name="req"></param>
        private void OnServerReceiveStartGame(ServerSession session, C2S_StartGameMsg req)
        {
            // 简单校验：只有房主能发
            if (session.PlayerId != _hostPlayerId)
            {
                Logger.Warning("NetworkController", "非房主尝试开始游戏，已拒绝");
                return;
            }

            Logger.Info("NetworkController", "房主发起开始，服务端向全员广播开始指令");
            // 广播给所有人（包括房主自己）
            _serverNetwork.Broadcast((int)MsgId.S2C_StartGame, new S2C_StartGameMsg());
        }
        /// <summary>
        /// (寻找空位)
        ///逻辑：遍历 0, 1, 2, 3 这四个数字（假定房间固定4个位置）。
        ///对于每个数字，去检查当前玩家的集合里，有没有人的 SlotIndex 等于这个数字。
        ///如果这个数字还没人占，就直接返回这个数字（优先靠前的坑位）。
        ///如果4个位置全被占了，返回 -1。
        /// </summary>
        /// <returns></returns>

        private int FindFreeSlot()
        {
            for (int i = 0; i < 4; i++)
            {
                bool taken = false;
                foreach (var p in _playersByPlayerId.Values)
                    if (p.SlotIndex == i) { taken = true; break; }
                if (!taken) return i;
            }
            return -1;
        }
        /// <summary>
        /// 这是整个房间同步的核心。这里的做法是“全量广播” + “千人千面”
        /// </summary>
        private void BroadcastRoomState()
        {
            //遍历所有在线连接：_serverManager.GetAllSessions()，给每一个连接都单独发一份房间状态。
            foreach (var session in _serverManager.GetAllSessions())
            {
                var rsp = new S2C_RoomStateMsg
                {
                    RoomId = 1,
                    RecipientPlayerId = session.PlayerId,
                };
                //将PlayerInfo转换为PlayerInfoMsg用于网络传输
                //组装数据（DTO 转换）：把服务端内部维护的 PlayerInfo 对象，转换成网络传输专用的 PlayerInfoMsg 结构体。
                foreach (var p in _playersByPlayerId.Values)
                {
                    rsp.Players.Add(new Network.Shared.Messages.PlayerInfoMsg
                    {
                        PlayerId = p.PlayerId,
                        CharacterName = p.CharacterName,
                        CharacterId = p.CharacterId,
                        IsHost = p.IsHost,
                        SlotIndex = p.SlotIndex
                    });
                }
                //排序：rsp.Players.Sort(...) 按照坑位索引排序，保证每个客户端收到的玩家列表顺序是一模一样的，不会因为字典的遍历顺序不同导致 UI 表现错乱
                rsp.Players.Sort((a, b) => a.SlotIndex.CompareTo(b.SlotIndex));
                //定向发送：注意 rsp.RecipientPlayerId = session.PlayerId;，虽然是广播，但包里的收件人ID被标记成了当前接受者，方便客户端校验，也方便后续扩展。
                _serverNetwork.SendToSession(session, (int)MsgId.S2C_RoomState, rsp);
            }
        }
        /// <summary>
        /// 当网络层检测到某个 session 断开时触发
        /// </summary>
        /// <param name="session"></param>
        private void OnServerSessionDisconnected(ServerSession session)
        {
            //清理数据：从字典里 Remove 掉该玩家。如果本来就不在字典里（比如还没进房间就断开连接了），直接 return。
            if (!_playersByPlayerId.Remove(session.PlayerId)) return;

            // 房主掉线：直接解散房间(简单处理)
            if (session.PlayerId == _hostPlayerId)
            {
                Logger.Info("Networkcontroller", "房主断线，房间解散");
                // TODO: 以后可以发给客户端 S2C_RoomClosed
                return;
            }
            //普通玩家掉线：如果不是房主，就重新调用 BroadcastRoomState()，把最新的玩家列表（少了掉线者）同步给剩下的玩家。
            BroadcastRoomState();
        }
        // 服务器：收到后回发所有玩家
      
        // ================== 客户端逻辑 ==================
        /// <summary>
        /// 连接成功后向服务端发送连接加入房间的请求，服务端处理后通过回复的数据来加入房间
        /// </summary>
        private void OnClientConnected()
        {
            Logger.Info("Networkcontroller", "客户端连接本机服务器成功，发送进房请求");
            _clientNetwork.Send((int)MsgId.C2S_EnterRoom, new C2S_EnterRoomMsg
            {
                CharacterName = characterName,
                CharacterId = characterId
            });
        }
        /// <summary>
        /// 客户端连接服务器失败后发布事件，此时处于CharacterSelectState状态下其内部执行OnConnectFailed方法
        /// </summary>
        /// <param name="error"></param>
        /// <param name="reason"></param>
        private void OnClientConnectFailed(ChannelError error, string reason)
        {
            Logger.Error("Network", $"连接失败: {error} - {reason}");
            EventBus.Publish(new NetworkConnectFailedEvent { Reason = reason });
        }
        private void OnClientDisconnected(ChannelError error)
        {
            Logger.Error("Network", $"与本地服务器断开: {error}");
            // 如果是超时或者异常断开，且之前进过房间，直接强制退回主菜单
            if (_roomEntered)
            {
                StopNetwork();
                EventBus.Publish(new RoomClosedEvent { Reason = "网络断开或房主已离开" });
            }
        }
        /// <summary>
        /// 触发UI跳转逻辑，这个方法被挂载在接收消息的逻辑上，也就是说，只有接收到消息才会跳转
        /// 消息是由客户端发送请求，服务端接收后进行广播接收后才进入房间
        /// </summary>
        /// <param name="rsp"></param>
        private void OnClientReceiveRoomState(S2C_RoomStateMsg rsp)
        {
            //Logger.Info("Network", $"[诊断] 收到房间状态，当前 _roomEntered = {_roomEntered}");

            // 记录自己的 PlayerId
            if (PlayerSession.PlayerId == -1 && rsp.RecipientPlayerId > 0)
                PlayerSession.PlayerId = rsp.RecipientPlayerId;

            var uiPlayers = new List<PlayerUIData>();
            foreach (var p in rsp.Players)
            {
                uiPlayers.Add(new PlayerUIData
                {
                    PlayerId = p.PlayerId,
                    CharacterName = p.CharacterName,
                    CharacterId = p.CharacterId,
                    IsHost = p.IsHost,
                    SlotIndex = p.SlotIndex,
                    IsMine = (p.PlayerId == PlayerSession.PlayerId)
                });
            }
            //缓存数据
            LatestRoomData = uiPlayers;
            // 第一次收到数据，才切换状态到 Room
            if (!_roomEntered)
            {
                _roomEntered = true;
                //Logger.Info("Network", "[诊断] 首次收到房间状态，即将发布 HostRoomReadyEvent");
                EventBus.Publish(new HostRoomReadyEvent
                {
                    IP = NetworkUtils.GetLocalIPv4(),
                    Port = GamePort
                });
                //这里发布后会一路走发布逻辑最终到RoomState的OnEnterAsync逻辑里
                //其中加载UI是awiat然后回到这里玩下执行导致发布数据优先于加载导致数据丢失
            }
            Logger.Info("Networkcontroller", $"客户端接收到数据[{Time.realtimeSinceStartup}] 准备发布 RoomDataUpdatedEvent (数据包大小——人数: {uiPlayers.Count})");
            EventBus.Publish(new RoomDataUpdatedEvent { Players = uiPlayers });
        }
        /// <summary>
        /// 客户端被动退房
        /// </summary>
        /// <param name="req"></param>
        private void OnClientReceiveRoomClosed(S2C_RoomClosedMsg req)
        {
            Logger.Warning("Networkcontroller", $"房间已关闭: {req.Reason}");
            StopNetwork(); // 彻底断开底层连接，不触发重连
            EventBus.Publish(new RoomClosedEvent { Reason = req.Reason });
        }
        /// <summary>
        /// host客户端点击开始游戏
        /// </summary>
        /// <param name="rsp"></param>
        private void OnClientReceiveStartGame(S2C_StartGameMsg rsp)
        {
            Logger.Info("NetworkController", "收到开始游戏广播，准备切换场景");
            // 发布业务事件，让状态机去执行切场景
            EventBus.Publish(new GameStartEvent());
        }
        /// <summary>
        /// 重连成功后的业务恢复逻辑
        /// </summary>
        private void OnClientReconnected()
        {
            Logger.Warning("Network", "网络重连成功，正在恢复业务状态（重新发送进房请求）...");

            // 重新发进房请求，这样服务端就知道这个新建立的 Session 对应哪个玩家了
            _clientNetwork.Send((int)MsgId.C2S_EnterRoom, new C2S_EnterRoomMsg
            {
                CharacterName = characterName,
                CharacterId = characterId
            });
        }



        /// <summary>本地玩家发送输入。上游：LocalPlayerNet；下游：_clientNetwork.Send</summary>
        public void SendPlayerInput(Vector2 move, float speedMultiplier)
        {
            _gameClient?.SendInput(move, speedMultiplier);
        }
        // 客户端：进场景后请求
        public void SendSceneReady() => _gameClient?.NotifySceneReady();

        public void SendUseItem(int configId) => _gameClient?.SendUseItem(configId);
        // ================== 共用逻辑 ==================
        /// <summary>
        /// 客户端或者房主主动退房
        /// </summary>
        public void LeaveRoom()
        {
            if (_isHost)
            {
                // 房主退房：必须先向所有客户端广播“房间已解散”，然后再关服务器
                if (_serverManager != null && _serverManager.IsRunning && _serverNetwork != null)
                {
                    Logger.Info("Networkcontroller", "房主解散房间，广播通知所有客户端...");
                    _serverNetwork.Broadcast((int)MsgId.S2C_RoomClosed, new S2C_RoomClosedMsg { Reason = "房主解散了房间" });
                }
                //可能由于同步退出导致消息队列清空还没发送
                //StopNetwork();
                //核心修复：给底层一点时间把广播包发出去，然后再杀服务器
                Invoke(nameof(StopNetwork), 0.5f);
            }
            else
            {
                // 客户端退房：礼貌性地发个退房请求（可选，但规范），然后自己断开
                if (_clientNetwork != null)
                {
                    Logger.Info("Networkcontroller", "客户端退出房间，通知服务端...");
                    _clientNetwork.Send((int)MsgId.C2S_LeaveRoom, new C2S_LeaveRoomMsg());
                }
                //同上
                //StopNetwork();
                // 核心修复：留出时间发 C2S_LeaveRoom
                Invoke(nameof(StopNetwork), 0.5f);
            }
        }
        /// <summary>
        /// host客户端点击startUI后调用这里的逻辑
        /// </summary>
        public void RequestStartGame()
        {
            if (_clientNetwork != null)
            {
                Logger.Info("NetworkController", "客户端向服务端发送开始游戏请求");
                _clientNetwork.Send((int)MsgId.C2S_StartGame, new C2S_StartGameMsg());
            }
        }
        private void Update()
        {
            _clientNetwork?.Update();
            if (!_isSpectating) return;

            // 队友全灭 → 退出
            var teammates = FindObjectsByType<NetworkPlayerView>(FindObjectsSortMode.None);
            if (teammates.Length == 0)
                QuitToMenu();
        }
        public void SendAttack(Vector2 aim, bool isMelee) => _gameClient?.SendAttack(aim, isMelee);
        public void SendRevive(int targetId) => _gameClient?.SendRevive(targetId);
        public void SendGiveUp() => _gameClient?.SendGiveUp();

        /// <summary>请求搜索箱子（联机）。上游：Searchable.Interact；下游：GameClient</summary>
        public void SendSearchChest(string chestId) => _gameClient?.SendSearchChest(chestId);

        /// <summary>请求拾取（联机）。上游：LootItem.PickUp；下游：GameClient</summary>
        public void SendPickup(int lootId) => _gameClient?.SendPickup(lootId);

        // <summary>显示死亡选择（旁观/退出）。上游：OnDeath（联机）。</summary>
        private void ShowDeathChoice()
        {
            // 打开一个简单的选择面板（需要 prefab：UI_DeathChoicePanel）
            var ui = UIManager.Instance.OpenUIAsync<DeathChoiceUI>("UI_DeathChoicePanel", UILayer.Popup);
            // 面板按钮回调绑定：旁观 → EnterSpectator；退出 → QuitToMenu
        }

        /// <summary>进入旁观：隐藏自己 + 关闭 HUD/背包 + 相机跟随队友。上游：OnDeath（联机）。</summary>
        public void EnterSpectator()
        {
            // ① 隐藏本地玩家
            var player = FindFirstObjectByType<PlayerStatus>();
            if (player != null) player.gameObject.SetActive(false);

            // ② 关闭 HUD / 背包 / 制作 / 设置（旁观不该有这些）
            UIManager.Instance?.CloseUI("UI_BattleHUD", destroy: true);
            UIManager.Instance?.CloseUI("UI_BackpackPanel", destroy: true);
            UIManager.Instance?.CloseUI("UI_CraftingPanel", destroy: true);
            UIManager.Instance?.CloseUI("UI_SettingsPanel", destroy: true);

            // ③ 相机跟随存活队友
            var cameraFollow = FindFirstObjectByType<CameraFollowSystem>();
            var teammates = FindObjectsByType<NetworkPlayerView>(FindObjectsSortMode.None);

            if (cameraFollow != null && teammates.Length > 0)
            {
                cameraFollow.SetTarget(teammates[0].transform);
                cameraFollow.SnapToTarget();
            }

            _isSpectating = true;
        }

        /// <summary>退出到主菜单（死亡选择）。</summary>
        /// <summary>退出到主菜单（死亡选择/旁观结束）。上游：DeathChoiceUI/Update；下游：PlayerDiedEvent</summary>
        public void QuitToMenu()
        {
            if (_quittingToMenu) return;
            _quittingToMenu = true;

            _isSpectating = false;

            // 恢复本地玩家（旁观时 SetActive(false) 隐藏了）
            var player = FindFirstObjectByType<PlayerStatus>();
            if (player != null && !player.gameObject.activeSelf)
                player.gameObject.SetActive(true);

            // 恢复相机（旁观时跟队友了）
            var cameraFollow = FindFirstObjectByType<CameraFollowSystem>();
            if (player != null && cameraFollow != null)
            {
                cameraFollow.SetTarget(player.transform);
                cameraFollow.SnapToTarget();
            }

            // 只走一条退出路径（避免和 RoomClosed 冲突）
            // 客户端断线由 OnClientDisconnected → RoomClosedEvent → BattleState.OnRoomClosed 处理
            EventBus.Publish(new PlayerDiedEvent());
        }

        public void SpawnLootServer(BaseItemConfigSO config, int amount, Vector3 pos)
        {
            _gameLoop?.SpawnLootServer(config, amount, pos);
        }
        /// <summary>敌人攻击玩家（服务器）。上游：EnemyEntity.TryAttack；下游：GameServerLoop</summary>
        public void HandleEnemyAttack(int playerId, float damage, float bleedChance)
        {
            _gameLoop?.HandleEnemyAttack(playerId, damage, bleedChance);
        }

    }
}