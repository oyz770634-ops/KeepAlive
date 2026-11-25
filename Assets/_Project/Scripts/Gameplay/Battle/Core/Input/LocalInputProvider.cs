using UnityEngine;
using KeepAlive.Gameplay.Controllers; // 你的 InputManager 命名空间
using UnityEngine.InputSystem;

namespace KeepAlive.Gameplay.Battle.Core.Input
{
    /// <summary>
    /// 直接桥接你现有的全局 InputManager
    /// </summary>
    public class LocalInputProvider : IInputProvider
    {
        // 直接桥接你现有的全局 InputManager
        public Vector2 MoveInput => InputManager.Instance.MoveInput;
        public Vector2 AimScreenPosition => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
        public bool AttackPressed => InputManager.Instance.AttackPressed;
        /// <summary>
        /// 交互值绑定键位为E,输入来源时InputManager,由脚本PlayerInteraction.Update轮询
        /// </summary>
        public bool InteractPressed => InputManager.Instance.InteractPressed;
        public bool CrouchHeld => InputManager.Instance.CrouchHeld;
        public bool SprintHeld => InputManager.Instance.SprintHeld;
        public bool ReloadPressed => InputManager.Instance.ReloadPressed;
        public bool QuickPickupPressed => InputManager.Instance.QuickPickupPressed;
    }
}