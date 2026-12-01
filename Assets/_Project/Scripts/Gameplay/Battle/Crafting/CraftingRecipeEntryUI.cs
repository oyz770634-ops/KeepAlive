using System.Text;
using KeepAlive.Gameplay.Battle.Entities.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KeepAlive.Gameplay.Battle.Crafting
{
    /// <summary>配方列表项：产物图标/名称、材料需求、制作按钮。</summary>
    public class CraftingRecipeEntryUI : MonoBehaviour
    {
        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _nameText;
        [SerializeField] private TextMeshProUGUI _ingredientText;
        [SerializeField] private Button _selectButton;      // 整行点击选中
        [SerializeField] private Image _selectBg;           // 选中高亮背景（可选）
        private RecipeSO _recipe;
        private CraftingUI _owner;
        public RecipeSO Recipe => _recipe;

        public void Setup(RecipeSO recipe, CraftingUI owner)
        {
            _recipe = recipe;
            _owner = owner;

            if (_icon != null) { _icon.sprite = recipe.Output?.ItemSprite; _icon.enabled = recipe.Output != null; }
            if (_nameText != null) _nameText.text = recipe.Output?.ItemName ?? recipe.RecipeName;

            if (_selectButton != null)
            {
                _selectButton.onClick.RemoveAllListeners();
                _selectButton.onClick.AddListener(() => owner.SelectRecipe(recipe));
            }

            SetSelected(false);
            Refresh();
        }

        /// <summary>刷新材料显示与按钮可点状态。上游：Setup/owner.Rebuild；下游：CraftingService.CanCraft</summary>
        public void Refresh()
        {
            var inventory = _owner?.Inventory;
            if (_recipe == null) return;
            if (_ingredientText != null && inventory != null)
                _ingredientText.text = BuildIngredientText(inventory, _recipe);
        }

        /// <summary>选中/取消选中：高亮背景。上游：CraftingUI.SelectRecipe；下游：_selectBg</summary>
        public void SetSelected(bool selected)
        {
            if (_selectBg != null) _selectBg.enabled = selected;   // 或改 color
        }



        /// <summary>生成材料需求文本（够=白，缺=红）。上游：Refresh/详情；下游：无</summary>
        public static string BuildIngredientText(PlayerInventory inventory, RecipeSO recipe)
        {
            var sb = new StringBuilder();
            foreach (var ing in recipe.Ingredients)
            {
                if (ing.Item == null) continue;
                int have = inventory.CountOf(ing.Item);
                bool enough = have >= ing.Amount;
                sb.AppendLine(enough
                    ? $"<color=#ffffff>{ing.Item.ItemName} x{ing.Amount}</color>"
                    : $"<color=#ff5555>{ing.Item.ItemName} x{ing.Amount}（缺 {ing.Amount - have}）</color>");
            }
            return sb.ToString();
        }
    }
}