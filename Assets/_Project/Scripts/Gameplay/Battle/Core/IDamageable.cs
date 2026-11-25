namespace KeepAlive.Gameplay.Battle.Core
{
    /// <summary>
    /// 所有可以被造成伤害的实体都必须实现这个接口
    /// </summary>
    public interface IDamageable
    {
        void TakeDamage(float damage, UnityEngine.Vector2 hitPoint);
    }
}
