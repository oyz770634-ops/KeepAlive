using UnityEngine;
using UnityEngine.InputSystem;

namespace KeepAlive.Gameplay.Controllers
{
    public class InputManager : MonoBehaviour
    {
        public static InputManager Instance { get; private set; }

        private InputSystem_Actions _inputActions;

        public Vector2 MoveInput { get; private set; }
        public Vector2 LookInput { get; private set; } // 鼠标位置或右摇杆
        public bool AttackPressed { get; private set; }
        public bool InteractPressed { get; private set; }
        public bool ReloadPressed { get; private set; }
        public bool BackpackPressed { get; private set; }
        public bool CrouchHeld { get; private set; }
        public bool SprintHeld { get; private set; }
        public bool QuickPickupPressed { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            _inputActions = new InputSystem_Actions();
        }

        private void OnEnable() => _inputActions.Enable();
        private void OnDisable() => _inputActions.Disable();

        private void Update()
        {
            if (InputManager.Instance == null) return;

            // 读取移动
            MoveInput = _inputActions.Player.Move.ReadValue<Vector2>();

            LookInput = _inputActions.Player.Look.ReadValue<Vector2>();

            // 读取开火 (按下那一帧为 true)
            // WasPressedThisFrame 意味着半自动：按住不放不会连发，想连发得改成 IsPressed()。
            AttackPressed = _inputActions.Player.Attack.WasPressedThisFrame();

            // 读取交互 (按下那一帧为 true)，交互键绑定为E
            InteractPressed = _inputActions.Player.Interact.WasPressedThisFrame();

            CrouchHeld = _inputActions.Player.Crouch.IsPressed();

            SprintHeld = _inputActions.Player.Sprint.IsPressed();

            ReloadPressed = _inputActions.Player.Reload.WasPressedThisFrame();

            BackpackPressed = _inputActions.Player.Backpack.WasPressedThisFrame();

            QuickPickupPressed = _inputActions.Player.QuickPickup.WasPressedThisFrame();
        }
    }
}