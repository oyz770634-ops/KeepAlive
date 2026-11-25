using UnityEngine;
using KeepAlive.Gameplay.Battle.Data;
using KeepAlive.Gameplay.Battle.Data.Item;

namespace KeepAlive.Gameplay.Battle.Core.Combat
{
    // 上下文：封装开火时需要传递的所有信息
    public struct WeaponContext
    {
        public WeaponItemConfigSO Config => RuntimeData?.Config;     // 武器配置
        public WeaponRuntimeData RuntimeData;  // 武器运行时数据
        public Transform FirePoint;            // 枪口/攻击点
        public Vector2 AimDirection;           // 瞄准方向
        public GameObject Owner;               // 武器拥有者（玩家）
    }

    // 策略接口：所有武器射击模式必须实现此接口
    public interface IWeaponBehavior
    {
        void Fire(WeaponContext context);
    }
}