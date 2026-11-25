using KeepAlive.Gameplay.Battle.Data.Item;
using UnityEngine;

[CreateAssetMenu(fileName = "NewPants", menuName = "GameConfig/Battle/Item/Equipment/Pants")]
public class PantsConfigSO : EquipmentConfigSO { private void OnValidate() { Type = ItemType.Material; } }
