using UnityEngine;
using UnityEngine.UI;
using TMPro;
using KeepAlive.Framework.UI;
using KeepAlive.Gameplay.Battle.Event;
using KeepAlive.Core;
using System.Collections;

namespace KeepAlive.Gameplay.Battle.UI
{
    public class BattleHUD : UIBase
    {
        [Header("生存状态")]
        [SerializeField] private Slider _healthSlider;
        [SerializeField] private Slider _hungerSlider;
        [SerializeField] private Slider _thirstSlider;   // 口渴条
        [SerializeField] private GameObject _bleedIcon;  // 出血图标（默认隐藏）

        [Header("武器状态")]
        [SerializeField] private TextMeshProUGUI _ammoText;

        [Header("交互提示")]
        [SerializeField] private TextMeshProUGUI _promptText;

        [Header("提示")]
        [SerializeField] private TextMeshProUGUI _toastText;

        [Header("区域")]
        [SerializeField] private TextMeshProUGUI _zoneNameText;


        private Coroutine _toastCoroutine;
        public override void OnInit()
        {
            // 订阅玩家状态变化
            EventBus.Subscribe<PlayerStatusChangedEvent>(OnPlayerStatusChanged);

            // 订阅武器弹药变化
            EventBus.Subscribe<WeaponAmmoChangedEvent>(OnWeaponAmmoChanged);

            EventBus.Subscribe<WeaponReloadStateChangedEvent>(OnWeaponReloadStateChanged);
            // 订阅附近的可交互物体
            EventBus.Subscribe<InteractPromptChangedEvent>(OnInteractPromptChanged);

            EventBus.Subscribe<GameplayToastEvent>(OnGameplayToast);

            // 订阅区域变化
            EventBus.Subscribe<ZoneChangedEvent>(OnZoneChanged, replayLast: true);
        }

        public override void OnDestroyUI()
        {
            // 如果你没有在 UIBase 里自动清理（你已经写了自动清理），其实可以省略这一步。
            // 但为了规范，显式退订是个好习惯。
            EventBus.Unsubscribe<PlayerStatusChangedEvent>(OnPlayerStatusChanged);
            EventBus.Unsubscribe<WeaponAmmoChangedEvent>(OnWeaponAmmoChanged);

            EventBus.Unsubscribe<WeaponReloadStateChangedEvent>(OnWeaponReloadStateChanged);

            EventBus.Unsubscribe<InteractPromptChangedEvent>(OnInteractPromptChanged);

            EventBus.Unsubscribe<GameplayToastEvent>(OnGameplayToast);

            EventBus.Unsubscribe<ZoneChangedEvent>(OnZoneChanged);
        }

        // ── 事件回调 ──

        private void OnPlayerStatusChanged(PlayerStatusChangedEvent evt)
        {
            // 计算百分比
            if (_healthSlider != null)
                _healthSlider.value = evt.CurrentHealth / evt.MaxHealth;

            if (_hungerSlider != null)
                _hungerSlider.value = evt.CurrentHunger / evt.MaxHunger;

            if (_thirstSlider != null)
                _thirstSlider.value = evt.CurrentThirst / evt.MaxThirst;

            if (_bleedIcon != null)
                _bleedIcon.SetActive(evt.IsBleeding);
        }

        private void OnWeaponAmmoChanged(WeaponAmmoChangedEvent evt)
        {
            if (_ammoText != null)
                _ammoText.text = $"{evt.CurrentAmmo} / {evt.MaxAmmo}";
        }

        private void OnWeaponReloadStateChanged(WeaponReloadStateChangedEvent evt)
        {
            if (_ammoText == null) return;
            if (evt.IsReloading) _ammoText.text = "RELOADING...";
        }
        /// <summary>
        /// 当文本变化时触发，由PlayerInteraction的NotifyPromptChanged()方法发布并传参数
        /// </summary>
        /// <param name="evt"></param>
        private void OnInteractPromptChanged(InteractPromptChangedEvent evt)
        {
            if (_promptText == null) return;

            bool hasPrompt = !string.IsNullOrEmpty(evt.Prompt);
            _promptText.gameObject.SetActive(hasPrompt);
            if (hasPrompt) _promptText.text = evt.Prompt;
        }

        private void OnGameplayToast(GameplayToastEvent evt)
        {
            if (_toastText == null) return;

            _toastText.gameObject.SetActive(true);
            _toastText.text = evt.Message;

            if (_toastCoroutine != null) StopCoroutine(_toastCoroutine);
            _toastCoroutine = StartCoroutine(HideToastAfter(2f));
        }


        /// <summary>区域切换时刷新区域名。上游：ZoneSystem 发 ZoneChangedEvent；下游：_zoneNameText</summary>
        private void OnZoneChanged(ZoneChangedEvent evt)
        {
            if (_zoneNameText == null) return;

            string zoneName = evt.NewZone != null ? evt.NewZone.ZoneName : string.Empty;
            _zoneNameText.text = zoneName;
            _zoneNameText.gameObject.SetActive(!string.IsNullOrEmpty(zoneName));
        }
        private IEnumerator HideToastAfter(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (_toastText != null) _toastText.gameObject.SetActive(false);
            _toastCoroutine = null;
        }
    }
}