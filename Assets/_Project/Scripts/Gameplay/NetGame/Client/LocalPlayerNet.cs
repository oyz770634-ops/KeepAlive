using KeepAlive.Gameplay.Battle.Core.Input;
using KeepAlive.Gameplay.Battle.Data.Item;
using KeepAlive.Gameplay.Battle.Entities;
using KeepAlive.Gameplay.Battle.Entities.Player;
using KeepAlive.Gameplay.Controllers;
using UnityEngine;

namespace KeepAlive.Gameplay.NetGame.Client
{
    /// <summary>本地玩家网络输入：移动 + 攻击 + 救援 + 放弃。</summary>
    public class LocalPlayerNet : MonoBehaviour
    {
        [SerializeField] private BaseItemConfigSO _firstAidKitConfig;   // FirstAidKit（Inspector 拖）

        private IInputProvider _inputProvider;
        private PlayerStatus _status;
        private WeaponController _weapon;
        private PlayerInventory _inventory;

        public void SetupInput(IInputProvider inputProvider) => _inputProvider = inputProvider;

        private void Awake()
        {
            _status = GetComponent<PlayerStatus>();
            _weapon = GetComponent<WeaponController>();
            _inventory = GetComponent<PlayerInventory>();
        }

        private void Update()
        {
            if (_inputProvider == null) return;

            // ① 移动
            float multiplier = 1f;
            if (_inputProvider.SprintHeld) multiplier = _status != null ? _status.Config.SprintMultiplier : 1.5f;
            else if (_inputProvider.CrouchHeld) multiplier = _status != null ? _status.Config.CrouchMultiplier : 0.5f;

            NetworkController.Instance?.SendPlayerInput(_inputProvider.MoveInput, multiplier);

            // 倒地：只能放弃/等待救援，不攻击
            if (_status != null && _status.Data != null && _status.Data.IsDowned)
            {
                if (_inputProvider.InteractPressed)   // 倒地时 E = 放弃（或接入 UI 按钮）
                    NetworkController.Instance?.SendGiveUp();
                return;
            }

            // ② 攻击
            if (_inputProvider.AttackPressed)
            {
                bool isMelee = _weapon != null && _weapon.Config is MeleeWeaponConfigSO;
                NetworkController.Instance?.SendAttack(GetAimDirection(), isMelee);
            }

            // ③ 救援（交互键）
            if (_inputProvider.InteractPressed)
                TryRevive();
        }

        private void TryRevive()
        {
            if (_inventory == null || _firstAidKitConfig == null) return;

            var views = FindObjectsByType<NetworkPlayerView>(FindObjectsSortMode.None);
            foreach (var view in views)
            {
                if (Vector2.Distance(transform.position, view.transform.position) > 1f) continue;

                if (_inventory.ConsumeByConfig(_firstAidKitConfig, 1))
                    NetworkController.Instance?.SendRevive(view.PlayerId);

                break;
            }
        }

        private Vector2 GetAimDirection()
        {
            var cam = Camera.main;
            if (cam == null) return Vector2.right;

            Vector2 mouse = _inputProvider.AimScreenPosition;
            Vector3 screenPos = new Vector3(mouse.x, mouse.y, Mathf.Abs(cam.transform.position.z));
            Vector3 world = cam.ScreenToWorldPoint(screenPos);

            return ((Vector2)(world - transform.position)).normalized;
        }
    }
}