using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Data.Item
{
    // ★ 新增物品大类
    public enum ItemType
    {
        Consumable, // 消耗品
        Weapon,     // 武器
        Ammo,       // 弹药
        Material    // 材料
    }
    public abstract class BaseItemConfigSO : ScriptableObject
    {
        [Header("基础信息")]
        public int ItemId;               // ★ 唯一ID（存读档和联机必备）
        public string ItemName;
        public Sprite ItemSprite;

        [Header("通用属性")]
        public ItemType Type;            // ★ 物品类型
        public int MaxStack = 1;         // ★ 最大堆叠数
    }
}