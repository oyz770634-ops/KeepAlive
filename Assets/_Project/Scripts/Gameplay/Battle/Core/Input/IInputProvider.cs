using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Core.Input
{
    /// <summary>
    /// 输入控制接口
    /// </summary>
    public interface IInputProvider
    {
        /// <summary>
        /// 移动方向
        /// </summary>
        Vector2 MoveInput { get; }
        Vector2 AimScreenPosition { get; } // 瞄准的屏幕坐标（本地鼠标，网络端由服务器同步）
        bool AttackPressed { get; }
        bool InteractPressed { get; }
        /// <summary>
        /// 蹲伏
        /// </summary>
        bool CrouchHeld { get; }
        /// <summary>
        /// 冲刺
        /// </summary>
        bool SprintHeld { get; }
        /// <summary>
        /// 换弹
        /// </summary>
        bool ReloadPressed { get; }
        /// <summary>快速拾取</summary>
        bool QuickPickupPressed { get; }
    }
}