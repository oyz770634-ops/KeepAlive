using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Data.Item
{
    
    /// <summary>
    /// 消耗品（回血/回饱食）
    /// </summary>
    [CreateAssetMenu(fileName = "NewConsumableItem", menuName = "GameConfig/Battle/Item/Consumable")]
    public class ConsumableConfigSO : BaseItemConfigSO
    {

        public enum EffectType { Health, Food, Water, StopBleeding }

        [Header("消耗品属性")]
        public EffectType Effect;
        public float RestoreAmount;

        // 方便在 Unity 面板里切换类型
        private void OnValidate() { Type = ItemType.Consumable; }
    }
}

