using UnityEngine;
using KeepAlive.Framework.Pool;
using KeepAlive.Gameplay.Battle.Core;
using KeepAlive.Gameplay.Battle.Data.Item;

namespace KeepAlive.Gameplay.Battle.Entities
{
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(CircleCollider2D))]
    public class LootItem : MonoBehaviour, IPoolable, IInteractable // ★ 实现接口
    {
        private BaseItemConfigSO _config;
        private SpriteRenderer _spriteRenderer;
        private LootItem _myPrefabCache;
        private int _amount = 1; // ★ 新增：掉落物包含的数量
        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            GetComponent<CircleCollider2D>().isTrigger = true;
        }

        public void Setup(BaseItemConfigSO config, LootItem prefabCache, int amount)
        {
            _config = config;
            _myPrefabCache = prefabCache;
            _amount = amount;
            _spriteRenderer.sprite = _config.ItemSprite;
        }

        // ── IInteractable 实现 ──
        public string GetPrompt()
        {
            if (_config == null) return string.Empty;
            return $"[E] 拾取 {_config.ItemName}";
        }

        public void Interact(PlayerStatus playerStatus, PlayerEquipment equipment)
        {
            if (_config == null) return;

            var inventory = playerStatus.GetComponent<PlayerInventory>();
            if (inventory == null) return;
            bool success = inventory.AddItem(_config, _amount);

            if (success)
            {
                Debug.Log($"[物品] 拾取了 {_config.ItemName} x{_amount} 进入背包");

                if (_config is WeaponItemConfigSO && equipment.GetCurrentWeapon() == null)
                {
                    var newWeapon = inventory.GetItemByConfig(_config);
                    if (newWeapon != null)
                    {
                        equipment.EquipWeapon(newWeapon);
                    }
                }

                DespawnSelf();
            }
        }

        private void DespawnSelf()
        {
            if (_myPrefabCache != null)
                PoolManager.Instance.Despawn(_myPrefabCache, this);
            else
                Destroy(gameObject);
        }

        public void OnCreate() { }
        public void OnSpawn()
        {
            _amount = 1; // 回收时重置
        }
        public void OnDespawn()
        {
            _config = null;
            _amount = 0;
        }
    }
}