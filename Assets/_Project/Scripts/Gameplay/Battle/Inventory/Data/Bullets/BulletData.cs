using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Data
{
    /// <summary>
    /// 子弹的运行时配置参数（由武器开火时注入）
    /// </summary>
    public struct BulletData
    {
        public float Speed;       // 飞行速度
        public float Damage;      // 伤害值
        public float LifeTime;    // 存活时间
        public int PierceCount;   // 穿透次数（预留，0为不穿透）
        public string HitSoundKey;// 音效资源
        public Sprite BulletSprite;   // 子弹飞行外观（来自弹药，空则用默认）
    }


}
