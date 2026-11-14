using UnityEngine;
using KeepAlive.Gameplay.Controllers; // 你的 InputManager 命名空间
using UnityEngine.InputSystem;

namespace KeepAlive.Gameplay.Battle.Core.Input
{
    public class LocalInputProvider : IInputProvider
    {
        // 直接桥接你现有的全局 InputManager
        public Vector2 MoveInput => InputManager.Instance.MoveInput;
        public Vector2 AimScreenPosition => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
        public bool AttackPressed => InputManager.Instance.AttackPressed;
        public bool InteractPressed => InputManager.Instance.InteractPressed;
        public bool CrouchHeld => InputManager.Instance.CrouchHeld;
        public bool SprintHeld => InputManager.Instance.SprintHeld;
    }
}