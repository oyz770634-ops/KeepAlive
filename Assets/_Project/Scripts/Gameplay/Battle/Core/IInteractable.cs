using KeepAlive.Gameplay.Battle.Entities;

namespace KeepAlive.Gameplay.Battle.Core
{
    /// <summary>
    /// 所有可交互物体（掉落物、门、NPC）的统一接口
    /// </summary>
    public interface IInteractable
    {
        // 获取交互提示文字（比如 "按 E 拾取 医疗包"）
        string GetPrompt();

        // 执行交互逻辑
        void Interact(PlayerStatus playerStatus, PlayerEquipment playerEquipment);
    }
}