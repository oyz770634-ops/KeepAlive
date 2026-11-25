using KeepAlive.Gameplay.Battle.Core;
using KeepAlive.Gameplay.Battle.Data.Item;
using UnityEngine;

namespace KeepAlive.Z_Test
{
    public class GridContainerTest : MonoBehaviour
    {
        private void Start()
        {
            var grid = new GridContainer(5, 4);

            var gunCfg = ScriptableObject.CreateInstance<RangedWeaponConfigSO>();
            gunCfg.Width = 1;
            gunCfg.Height = 4;
            var gun = new ItemInstance(gunCfg);
            var ammo = new ItemInstance(ScriptableObject.CreateInstance<AmmoConfigSO>(), 60);
            var medkit = new ItemInstance(ScriptableObject.CreateInstance<ConsumableConfigSO>(), 1);

            Debug.Log($"¢Ù ·ÅÇ¹(0,0): {grid.TryPlace(gun, 0, 0, false)}");                    // True
            Debug.Log($"¢Ú ÖØµþ·Åµ¯Ò©(0,0): {grid.CanPlace(ammo, 0, 0, false)}");              // False
            grid.FindFreeSpot(ammo, out int x, out int y);
            Debug.Log($"¢Û µ¯Ò©¿ÕÎ»: ({x},{y}) ·ÅÖÃ: {grid.TryPlace(ammo, x, y, false)}");     // (4,0) True
            Debug.Log($"¢Ü Ô½½ç·ÅÇ¹(4,0): {grid.CanPlace(gun, 4, 0, false)}");                // False
            Debug.Log($"¢Ý Ðý×ªÇ¹(1x4¡ú4x1): {grid.TryRotate(gun)}");                          // True
            Debug.Log($"¢Þ ÒÆ³ýÇ¹: {grid.Remove(gun)}");                                      // True
            Debug.Log($"¢ß ÒÆ³ýºó(0,0)¿ÕÏÐ: {grid.CanPlace(medkit, 0, 0, false)}");           // True
        }
    }
}