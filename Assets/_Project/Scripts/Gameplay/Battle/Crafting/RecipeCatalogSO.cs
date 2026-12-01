using System.Collections.Generic;
using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Crafting
{
    /// <summary>
    /// 配方目录：集中存放所有配方，供解锁初始化与 UI 读取。
    /// 资产：Assets/_Project/Data/Recipes/RecipeCatalog.asset
    /// </summary>
    [CreateAssetMenu(menuName = "KeepAlive/Recipe Catalog", fileName = "RecipeCatalog")]
    public class RecipeCatalogSO : ScriptableObject
    {
        public List<RecipeSO> AllRecipes = new List<RecipeSO>();
    }
}