using UnityEngine;
using KeepAlive.Gameplay.Battle.Core;
using KeepAlive.Gameplay.Battle.Data.Item;

namespace KeepAlive.Gameplay.Battle.Entities
{
    public class PlayerEquipment : MonoBehaviour
    {
        [SerializeField] private Transform _weaponPivot;

        private WeaponController _currentWeapon;
        private GameObject _currentWeaponObj;
        private ItemInstance _currentWeaponInstance; // 记录当前装备的武器数据

        /// <summary>
        /// 从背包装备一把武器
        /// </summary>
        public void EquipWeapon(ItemInstance weaponInstance)
        {
            if (weaponInstance?.Config is not WeaponItemConfigSO weaponConfig) return;

            // 1. 卸载旧武器
            UnequipWeapon();

            // 2. 实例化新的武器模型
            GameObject prefab = null;
            if (weaponConfig is MeleeWeaponConfigSO melee) prefab = melee.WeaponPrefab;
            else if (weaponConfig is RangedWeaponConfigSO ranged) prefab = ranged.WeaponPrefab;

            if (prefab == null) return;

            _currentWeaponObj = Instantiate(prefab, _weaponPivot);
            _currentWeaponObj.transform.localPosition = Vector3.zero;
            _currentWeaponObj.transform.localRotation = Quaternion.identity;

            _currentWeapon = _currentWeaponObj.GetComponent<WeaponController>();
            _currentWeaponInstance = weaponInstance;

            if (_currentWeapon != null)
            {
                // 联动：将背包传给武器，并将持有的 WeaponData 传过去
                var inventory = GetComponent<PlayerInventory>();
                _currentWeapon.Init(weaponInstance, inventory);
                GetComponent<PlayerCombat>()?.SetCurrentWeapon(_currentWeapon);
            }
        }

        public void UnequipWeapon()
        {
            if (_currentWeaponObj != null)
            {
                Destroy(_currentWeaponObj);
                _currentWeaponObj = null;
                _currentWeapon = null;
                _currentWeaponInstance = null;
            }
        }

        public WeaponController GetCurrentWeapon() => _currentWeapon;
    }
}