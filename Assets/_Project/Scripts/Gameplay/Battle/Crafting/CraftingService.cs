using System.Collections.Generic;
using KeepAlive.Gameplay.Battle.Entities.Player;
using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Crafting
{
    /// <summary>
    /// 制作服务：配方解锁查询、可做判断、执行制作。
    /// 纯静态，不挂场景，依赖 PlayerInventory + PlayerItemUser。
    /// </summary>
    public static class CraftingService
    {
        /// <summary>返回已解锁且当前阶段可做的配方（基础阶段 = 全部已解锁配方）。上游：CraftingUI；下游：PlayerInventory.IsRecipeUnlocked</summary>
        public static List<RecipeSO> GetUnlockedRecipes(PlayerInventory inventory, IReadOnlyList<RecipeSO> allRecipes)
        {
            var result = new List<RecipeSO>();
            if (inventory == null) return result;

            foreach (var recipe in allRecipes)
                if (recipe != null && inventory.IsRecipeUnlocked(recipe.RecipeId))
                    result.Add(recipe);
            return result;
        }

        /// <summary>材料是否足够。上游：CraftingUI 高亮按钮；下游：PlayerInventory.CountOf</summary>
        public static bool CanCraft(PlayerInventory inventory, RecipeSO recipe)
        {
            if (inventory == null || recipe == null) return false;

            foreach (var ing in recipe.Ingredients)
            {
                if (ing.Item == null) continue;
                if (inventory.CountOf(ing.Item) < ing.Amount) return false;
            }
            return true;
        }

        /// <summary>执行制作：扣材料 + 生成产物（背包满则掉地上）。上游：CraftingUI；下游：ConsumeByConfig/AddItem/SpawnItemAtFeet</summary>
        public static bool Craft(PlayerInventory inventory, PlayerItemUser itemUser, RecipeSO recipe)
        {
            if (inventory == null || recipe == null) return false;
            if (recipe.Output == null) return false;
            if (!CanCraft(inventory, recipe)) return false;

            // ① 扣材料（原子：先核对，再逐个扣）
            foreach (var ing in recipe.Ingredients)
            {
                if (ing.Item == null) continue;
                if (!inventory.ConsumeByConfig(ing.Item, ing.Amount)) return false;
            }

            // ② 生成产物：优先进背包，放不下的掉地上
            int added = inventory.AddItem(recipe.Output, recipe.OutputAmount);
            int dropped = recipe.OutputAmount - added;

            if (dropped > 0 && itemUser != null)
                itemUser.SpawnItemAtFeet(recipe.Output, dropped);

            return true;
        }
    }
}