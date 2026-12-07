using KeepAlive.Core;
using KeepAlive.Framework.Pool;
using KeepAlive.Gameplay.Battle.Core;
using KeepAlive.Gameplay.Battle.Data.Item;
using KeepAlive.Gameplay.Battle.Entities.Player;
using KeepAlive.Gameplay.Battle.Event;
using KeepAlive.Gameplay.Controllers;
using UnityEngine;
using Logger = KeepAlive.Core.Logger;

namespace KeepAlive.Gameplay.Battle.Entities
{
    /// <summary>地上掉落物：实现 IPickupable，使用对象池</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(CircleCollider2D))]
    public class LootItem : MonoBehaviour, IPoolable, IPickupable
    {
        private BaseItemConfigSO _config;
        private SpriteRenderer _spriteRenderer;
        private LootItem _myPrefabCache;
        private int _amount = 1;
        /// <summary>网络唯一 ID（服务器分配）。</summary>
        public int NetworkLootId { get; private set; }
        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            GetComponent<CircleCollider2D>().isTrigger = true;
        }

        /// <summary>初始化掉落内容</summary>
        public void Setup(BaseItemConfigSO config, LootItem prefabCache, int amount)
        {
            _config = config;
            _myPrefabCache = prefabCache;
            _amount = Mathf.Max(1, amount);

            if (_spriteRenderer == null) _spriteRenderer = GetComponent<SpriteRenderer>();
            if (_config == null) return;

            if (_config.ItemSprite != null)
            {
                _spriteRenderer.sprite = _config.ItemSprite;
                _spriteRenderer.enabled = true;
            }
            else
            {
                Logger.Warning("Loot", $"[{_config.ItemName}] 未配置 ItemSprite，使用占位图");
            }
        }

        // ── IPickupable ──
        public string ItemName => _config != null ? _config.ItemName : string.Empty;
        public Sprite ItemIcon => _config != null ? _config.ItemSprite : null;
        public int Amount => _amount;
        public BaseItemConfigSO Config => _config;
        public void SetNetworkId(int id) => NetworkLootId = id;

        /// <summary>拾取提示文案</summary>
        public string GetPrompt()
        {
            if (_config == null) return string.Empty;
            return $"[F] 拾取 {_config.ItemName} x{_amount}";
        }

        /// <summary>拾取：放入背包并扣减数量；背包满返回 0 并提示</summary>
        public int PickUp(PlayerInventory inventory)
        {
            if (_config == null || inventory == null) return 0;

            int added = inventory.AddItem(_config, _amount);
            if (added <= 0)
            {
                EventBus.Publish(new GameplayToastEvent { Message = "背包已满" });
                return 0;
            }

            _amount -= added;
            Logger.Info("LootItem", $"[物品] 拾取了 {_config.ItemName} x{added}");

            // 拾到武器且主武器槽为空 → 自动装备
            if (_config is WeaponItemConfigSO
                && inventory.GetSlotItem(EquipmentSlotType.PrimaryWeapon) == null)
            {
                var weaponItem = inventory.GetItemByConfig(_config);
                if (weaponItem != null)
                    inventory.EquipToSlot(EquipmentSlotType.PrimaryWeapon, weaponItem);
            }

            // 联机：通知服务器移除
            if (NetworkLootId > 0 && NetworkController.Instance != null
                && NetworkController.Instance.IsMultiplayer)
            {
                NetworkController.Instance.SendPickup(NetworkLootId);
            }

            if (_amount <= 0) DespawnSelf();
            return added;
        }

        private void DespawnSelf()
        {
            if (_myPrefabCache != null)
                PoolManager.Instance.Despawn(_myPrefabCache, this);
            else
                Destroy(gameObject);
        }

        // ── IPoolable ──
        public void OnCreate() { }
        public void OnSpawn() { _amount = 1; }
        public void OnDespawn() { _config = null; _amount = 0; }
    }
}