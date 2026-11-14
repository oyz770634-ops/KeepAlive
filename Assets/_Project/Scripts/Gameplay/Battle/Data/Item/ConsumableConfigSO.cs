// ConsumableConfigSO.cs
using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Data.Item
{
    [CreateAssetMenu(fileName = "NewConsumableItem", menuName = "GameConfig/Battle/Item/Consumable")]
    public class ConsumableConfigSO : BaseItemConfigSO
    {
        public enum EffectType { Health, Food }
        [Header("消耗品属性")]
        public EffectType Effect;
        public float RestoreAmount;

        // 方便在 Unity 面板里切换类型
        private void OnValidate() { Type = ItemType.Consumable; }
    }
}

