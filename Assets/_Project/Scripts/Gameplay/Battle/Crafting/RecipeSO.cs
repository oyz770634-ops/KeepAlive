using System;
using System.Collections.Generic;
using KeepAlive.Gameplay.Battle.Data.Item;
using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Crafting
{
    /// <summary>制作台类型（None=随身，其余为拓展）</summary>
    public enum RecipeStationType
    {
        None,        // 随身可做
        Workbench,   // 工作台
        Campfire,    // 篝火
    }

    /// <summary>配方材料条目</summary>
    [Serializable]
    public struct RecipeIngredient
    {
        public BaseItemConfigSO Item;
        public int Amount;
    }

    /// <summary>
    /// 制作配方：产物 + 材料 + 解锁方式。
    /// 资产存放：Assets/_Project/Data/Recipes/Recipe_XXX.asset
    /// </summary>
    [CreateAssetMenu(menuName = "KeepAlive/Recipe", fileName = "Recipe_")]
    public class RecipeSO : ScriptableObject
    {
        [Header("标识")]
        public string RecipeId;
        public string RecipeName;

        [Header("产物")]
        public BaseItemConfigSO Output;
        public int OutputAmount = 1;

        [Header("材料")]
        public List<RecipeIngredient> Ingredients = new List<RecipeIngredient>();

        [Header("解锁")]
        public bool IsBaseRecipe = true;   // true = 默认解锁（基础生命维持类）

        [Header("制作台（拓展）")]
        public RecipeStationType Station = RecipeStationType.None;
        public float CraftTime;            // 0 = 即时
    }
}