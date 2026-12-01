using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Data.Item
{
    //新增物品大类
    public enum ItemType
    {
        Consumable, // 消耗品
        Weapon,     // 武器
        Ammo,       // 弹药
        Material    // 材料
    }

    /// <summary>
    /// 物品抽象基类
    /// </summary>
    public abstract class BaseItemConfigSO : ScriptableObject
    {
        [Header("基础信息")]
        public int ItemId;               //唯一ID（存读档和联机必备）
        public string ItemName;
        public Sprite ItemSprite;

        [Header("通用属性")]
        public ItemType Type;            //物品类型
        public int MaxStack = 1;         //最大堆叠数

        [Header("格子占位")]
        [Min(1)] public int Width = 1;   // 占几列（横）
        [Min(1)] public int Height = 1;  // 占几行（竖）
        public bool CanRotate = true;    // 是否允许旋转 90°

        [Header("描述")]
        [TextArea(2, 5)] public string Description;   // 物品介绍（Tooltip 显示）
    }
}