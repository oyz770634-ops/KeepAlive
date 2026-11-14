using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Core.Input
{
    public interface IInputProvider
    {
        Vector2 MoveInput { get; }
        Vector2 AimScreenPosition { get; } // 瞄准的屏幕坐标（本地鼠标，网络端由服务器同步）
        bool AttackPressed { get; }
        bool InteractPressed { get; }
        bool CrouchHeld { get; }
        bool SprintHeld { get; }
    }
}