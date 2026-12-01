using KeepAlive.Framework.UI;
using KeepAlive.Gameplay.Battle.Entities.Player;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KeepAlive.Gameplay.Battle.Crafting
{
    /// <summary>
    /// 制作面板：显示已解锁配方、材料需求，点击制作。
    /// </summary>
    public class CraftingUI : UIBase
    {
        [Header("制作按钮（统一）")]
        [SerializeField] private Button _craftButton;
        [SerializeField] private TextMeshProUGUI _detailIngredients;   // 详情材料（可选）


        [Header("配方")]
        [SerializeField] private RecipeCatalogSO _catalog;

        [Header("列表")]
        [SerializeField] private Transform _listRoot;
        [SerializeField] private CraftingRecipeEntryUI _entryPrefab;

        [Header("关闭按钮")]
        [SerializeField] private Button _closeButton;

        private CraftingPresenter _presenter;

        private PlayerInventory _inventory;
        private PlayerItemUser _itemUser;
        private RecipeSO _selectedRecipe;
        private readonly List<CraftingRecipeEntryUI> _entries = new();
        public PlayerInventory Inventory => _inventory;

        public override void OnInit()
        {
            var player = FindFirstObjectByType<PlayerStatus>();
            if (player == null) return;

            _inventory = player.GetComponent<PlayerInventory>();
            _itemUser = player.GetComponent<PlayerItemUser>();
            if (_craftButton != null)
            {
                _craftButton.onClick.RemoveAllListeners();
                _craftButton.onClick.AddListener(Craft);
            }
        }


        public override void OnShow()
        {
            gameObject.SetActive(true);
            _selectedRecipe = null;
            Rebuild();
            RefreshCraftButton();
        }

        public override void OnHide()
        {
            gameObject.SetActive(false);
        }

        public override void OnDestroyUI() { }

        /// <summary>重建配方列表。上游：OnShow/Craft；下游：CraftingService.GetUnlockedRecipes</summary>
        public void Rebuild()
        {
            foreach (var e in _entries) if (e != null) Destroy(e.gameObject);
            _entries.Clear();

            if (_inventory == null || _catalog == null || _entryPrefab == null || _listRoot == null) return;

            var recipes = CraftingService.GetUnlockedRecipes(_inventory, _catalog.AllRecipes);
            foreach (var recipe in recipes)
            {
                var entry = Instantiate(_entryPrefab, _listRoot);
                entry.Setup(recipe, this);
                _entries.Add(entry);
            }
        }
        /// <summary>选中配方。上游：CraftingRecipeEntryUI 点击；下游：RefreshCraftButton</summary>
        public void SelectRecipe(RecipeSO recipe)
        {
            _selectedRecipe = recipe;

            foreach (var e in _entries)
                if (e != null) e.SetSelected(e.Recipe == recipe);
            RefreshDetail();
            RefreshCraftButton();
        }

        /// <summary>刷新详情材料文本。上游：SelectRecipe/Craft；下游：_detailIngredients</summary>
        private void RefreshDetail()
        {
            if (_detailIngredients == null) return;

            if (_selectedRecipe == null || _inventory == null)
            {
                _detailIngredients.text = string.Empty;
                return;
            }

            _detailIngredients.text = CraftingRecipeEntryUI.BuildIngredientText(_inventory, _selectedRecipe);
        }


        /// <summary>统一制作按钮点击。上游：_craftButton；下游：CraftingService.Craft</summary>
        public void Craft()
        {
            if (_selectedRecipe == null) return;
            if (CraftingService.Craft(_inventory, _itemUser, _selectedRecipe))
            {
                Rebuild();
                SelectRecipe(_selectedRecipe);   // ← 恢复选中 + 刷新详情/按钮
            }
        }
        /// <summary>刷新统一制作按钮：可做=高亮，无选中/不可做=灰。上游：SelectRecipe/Craft/Rebuild；下游：CraftingService.CanCraft</summary>
        private void RefreshCraftButton()
        {
            if (_craftButton == null) return;
            _craftButton.interactable =
                _selectedRecipe != null && CraftingService.CanCraft(_inventory, _selectedRecipe);
        }
        /// <summary>注入 Presenter（打开时由 CraftingPresenter 调用）。上游：CraftingPresenter.Open；下游：_closeButton</summary>
        public void BindPresenter(CraftingPresenter presenter)
        {
            _presenter = presenter;

            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveAllListeners();
                _closeButton.onClick.AddListener(() => _presenter?.Toggle());
            }
        }
    }
}