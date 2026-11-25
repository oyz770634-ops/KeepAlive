using KeepAlive.Gameplay.Battle.Data.Item;
using UnityEngine;

[CreateAssetMenu(fileName = "NewArmor", menuName = "GameConfig/Battle/Item/Equipment/Armor")]
public class ArmorConfigSO : EquipmentConfigSO { private void OnValidate() { Type = ItemType.Material; } }