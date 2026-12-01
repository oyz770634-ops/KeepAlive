using KeepAlive.Gameplay.Battle.Data.Item;
using KeepAlive.Gameplay.Battle.Entities.Player;
using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Core
{
    /// <summary>
    /// 可拾取物接口（地上掉落物实现）。
    /// 查询部分供附近拾取面板渲染，PickUp 执行拾取。
    /// </summary>
    public interface IPickupable
    {
        BaseItemConfigSO Config { get; }
        string ItemName { get; }     // 物品名
        Sprite ItemIcon { get; }     // 图标
        int Amount { get; }          // 剩余数量
        string GetPrompt();          // 拾取提示文案
        int PickUp(PlayerInventory inventory);   // 拾取，返回实际拾取数量（0 = 失败）
    }
}