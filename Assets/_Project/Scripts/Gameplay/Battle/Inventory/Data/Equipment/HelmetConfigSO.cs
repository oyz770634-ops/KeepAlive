using KeepAlive.Gameplay.Battle.Data.Item;
using UnityEngine;

[CreateAssetMenu(fileName = "NewHelmet", menuName = "GameConfig/Battle/Item/Equipment/Helmet")]
public class HelmetConfigSO : EquipmentConfigSO { private void OnValidate() { Type = ItemType.Material; } }