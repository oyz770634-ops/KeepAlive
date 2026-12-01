using KeepAlive.Gameplay.Battle.Data.Item;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KeepAlive.Gameplay.Battle.UI
{
    /// <summary>
    /// 物品提示面板：悬停显示名称/描述/属性，跟随鼠标。
    /// 场景常驻单例（放 HUD 层）。
    /// </summary>
    public class ItemTooltipUI : MonoBehaviour
    {
        public static ItemTooltipUI Instance { get; private set; }

        [SerializeField] private GameObject _root;
        [SerializeField] private TextMeshProUGUI _nameText;
        [SerializeField] private TextMeshProUGUI _descText;
        [SerializeField] private TextMeshProUGUI _infoText;
        [SerializeField] private RectTransform _panel;
        [SerializeField] private Vector2 _offset = new Vector2(16f, -16f);

        private void Awake()
        {
            Instance = this;
            HideTooltip();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>显示提示（静态入口）。上游：ItemCellUI/LootEntryUI 的 PointerEnter；下游：Show</summary>
        public static void ShowFor(BaseItemConfigSO config, Vector2 screenPos)
        {
            if (Instance != null) Instance.Show(config, screenPos);
        }

        /// <summary>隐藏提示（静态入口）。上游：PointerExit；下游：无</summary>
        public static void HideTooltip()
        {
            if (Instance != null && Instance._root != null)
                Instance._root.SetActive(false);
        }

        private void Show(BaseItemConfigSO config, Vector2 screenPos)
        {
            if (config == null)
            {
                HideTooltip();
                return;
            }

            _root.SetActive(true);

            if (_nameText != null) _nameText.text = config.ItemName;

            if (_descText != null)
                _descText.text = string.IsNullOrEmpty(config.Description) ? "" : config.Description;

            if (_infoText != null)
                _infoText.text = $"类型：{config.Type}\n堆叠上限：{config.MaxStack}\n占格：{config.Width}×{config.Height}";

            MoveTo(screenPos);
        }

        private void Update()
        {
            if (_root == null || !_root.activeSelf) return;
            if (Mouse.current == null) return;

            MoveTo(Mouse.current.position.ReadValue());
        }

        /// <summary>面板跟随鼠标（屏幕坐标）。上游：Show/Update；下游：无</summary>
        private void MoveTo(Vector2 screenPos)
        {
            if (_panel == null) return;
            _panel.position = screenPos + _offset;
        }
    }
}