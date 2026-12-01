using KeepAlive.Framework.Pool;
using KeepAlive.Gameplay.Battle.Core;
using KeepAlive.Gameplay.Battle.Data.Item;
using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Entities.Player
{
    /// <summary>
    /// 物品使用入口：目前只处理消耗品，供背包 UI 调用
    /// </summary>
    [RequireComponent(typeof(PlayerStatus))]
    [RequireComponent(typeof(PlayerInventory))]
    public class PlayerItemUser : MonoBehaviour
    {
        private PlayerStatus _status;
        private PlayerInventory _inventory;

        [Header("丢弃")]
        [SerializeField] private LootItem _lootItemPrefab;   // 拖 LootItem.prefab

        private void Awake()
        {
            _status = GetComponent<PlayerStatus>();
            _inventory = GetComponent<PlayerInventory>();
        }

        /// <summary>
        /// 尝试使用一个消耗品，成功返回 true
        /// </summary>
        public bool TryUse(ItemInstance item)
        {
            if (item == null || item.StackCount <= 0) return false;
            if (item.Config is not ConsumableConfigSO consumable) return false;
            if (_status.Data == null || _status.Data.IsDead) return false;

            switch (consumable.Effect)
            {
                case ConsumableConfigSO.EffectType.Health:
                    _status.Data.Heal(consumable.RestoreAmount);
                    break;
                case ConsumableConfigSO.EffectType.Food:
                    _status.Data.AddHunger(consumable.RestoreAmount);
                    break;
                case ConsumableConfigSO.EffectType.Water:
                    _status.Data.AddThirst(consumable.RestoreAmount);
                    break;
                case ConsumableConfigSO.EffectType.StopBleeding:
                    _status.Data.StopBleeding();
                    break;
                default:
                    return false;
            }

            _inventory.ConsumeStack(item, 1);
            return true;
        }

        /// <summary>丢弃整个堆叠：从背包移除，并在玩家脚下生成掉落物</summary>
        public bool Drop(ItemInstance item)
        {
            if (item == null || item.StackCount <= 0) return false;

            var config = item.Config;
            int amount = item.StackCount;
            _inventory.ConsumeStack(item, amount);
            SpawnItemAtFeet(config, amount);
            return true;
        }

        /// <summary>在玩家脚下生成一个掉落物。上游：Drop / CraftingService.Craft；下游：PoolManager.Spawn</summary>
        public void SpawnItemAtFeet(BaseItemConfigSO config, int amount)
        {
            if (config == null || amount <= 0) return;
            if (_lootItemPrefab == null || PoolManager.Instance == null) return;

            var loot = PoolManager.Instance.Spawn(_lootItemPrefab, 5);
            if (loot == null) return;

            Vector3 offset = new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.5f, 0.5f), 0f);
            loot.transform.position = transform.position + offset;
            loot.Setup(config, _lootItemPrefab, amount);
        }
    }


}