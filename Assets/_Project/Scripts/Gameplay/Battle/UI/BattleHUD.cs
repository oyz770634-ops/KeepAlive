using UnityEngine;
using UnityEngine.UI;
using TMPro;
using KeepAlive.Framework.UI;
using KeepAlive.Gameplay.Battle.Event;
using KeepAlive.Core;

namespace KeepAlive.Gameplay.Battle.UI
{
    public class BattleHUD : UIBase
    {
        [Header("生存状态")]
        [SerializeField] private Slider _healthSlider;
        [SerializeField] private Slider _hungerSlider;

        [Header("武器状态")]
        [SerializeField] private TextMeshProUGUI _ammoText;

        public override void OnInit()
        {
            // 订阅玩家状态变化
            EventBus.Subscribe<PlayerStatusChangedEvent>(OnPlayerStatusChanged);

            // 订阅武器弹药变化
            EventBus.Subscribe<WeaponAmmoChangedEvent>(OnWeaponAmmoChanged);
        }

        public override void OnDestroyUI()
        {
            // 如果你没有在 UIBase 里自动清理（你已经写了自动清理），其实可以省略这一步。
            // 但为了规范，显式退订是个好习惯。
            EventBus.Unsubscribe<PlayerStatusChangedEvent>(OnPlayerStatusChanged);
            EventBus.Unsubscribe<WeaponAmmoChangedEvent>(OnWeaponAmmoChanged);
        }

        // ── 事件回调 ──

        private void OnPlayerStatusChanged(PlayerStatusChangedEvent evt)
        {
            // 计算百分比
            if (_healthSlider != null)
                _healthSlider.value = evt.CurrentHealth / evt.MaxHealth;

            if (_hungerSlider != null)
                _hungerSlider.value = evt.CurrentHunger / evt.MaxHunger;
        }

        private void OnWeaponAmmoChanged(WeaponAmmoChangedEvent evt)
        {
            if (_ammoText != null)
                _ammoText.text = $"{evt.CurrentAmmo} / {evt.MaxAmmo}";
        }
    }
}