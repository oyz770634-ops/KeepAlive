using KeepAlive.Gameplay.Battle.Entities.Player;

namespace KeepAlive.Gameplay.Battle.Core
{
    /// <summary>
    /// 所有可交互物体（掉落物、门、NPC）的统一接口
    /// </summary>
    public interface IInteractable
    {
        /// <summary>
        /// 获取交互提示文字（比如 "按 E 拾取 医疗包"）
        /// </summary>
        /// <returns></returns>
        string GetPrompt();

        /// <summary>
        /// 执行交互逻辑
        /// </summary>
        /// <param name="playerStatus"></param>
        /// <param name="playerEquipment"></param>
        void Interact(PlayerStatus playerStatus, PlayerEquipment playerEquipment);
    }
}