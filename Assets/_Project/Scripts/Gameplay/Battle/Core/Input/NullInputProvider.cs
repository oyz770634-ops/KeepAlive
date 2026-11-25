using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Core.Input
{
    /// <summary>空输入：UI 打开时阻断玩家操作</summary>
    public class NullInputProvider : IInputProvider
    {
        public Vector2 MoveInput => Vector2.zero;
        public Vector2 AimScreenPosition => new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        public bool AttackPressed => false;
        public bool InteractPressed => false;
        public bool CrouchHeld => false;
        public bool SprintHeld => false;
        public bool ReloadPressed => false;
        public bool QuickPickupPressed => false;
    }
}