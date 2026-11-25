using KeepAlive.Core;
using KeepAlive.Framework.UI;
using KeepAlive.Gameplay.Events.UI;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KeepAlive.Gameplay.UI
{
    public class ResultUI : UIBase
    {
        [SerializeField] private TextMeshProUGUI _txtSurvivalTime;
        [SerializeField] private Button _btnBackToMenu;

        public override void OnInit()
        {
            _btnBackToMenu.onClick.AddListener(() =>
            {
                // 点击返回，发出事件
                EventBus.Publish(new BackToMainMenuFromResultEvent());
            });
        }

        public void SetResult(float survivalSeconds)
        {
            if (_txtSurvivalTime == null) return;

            var t = TimeSpan.FromSeconds(Mathf.Max(0f, survivalSeconds));
            _txtSurvivalTime.text = $"Survived  {(int)t.TotalMinutes:00}:{t.Seconds:00}";
        }
    }
}
