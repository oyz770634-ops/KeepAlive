using UnityEngine;
using KeepAlive.Framework.Pool;
using KeepAlive.Gameplay.Battle.Data;

namespace KeepAlive.Gameplay.Battle.Entities
{
    public class Bullet : MonoBehaviour, IPoolable
    {
        [Header("子弹配置")]
        [SerializeField] private BulletConfigSO _config;

        private Rigidbody2D _rb;
        private float _currentLifeTime;
        private Bullet _myPrefabCache; // 用于对象池回收
        private float _runtimeDamage;// 新增：运行时伤害

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
        }

        /// <summary>
        /// 现在的 Setup 极其干净，只需要方向，不需要管伤害了
        /// </summary>
        public void Setup(Vector2 direction, Bullet prefabCache, BulletData data)
        {
            _myPrefabCache = prefabCache;

            // 使用数据包里的数据
            _runtimeDamage = data.Damage;
            _currentLifeTime = data.LifeTime;

            // 设置速度
            _rb.linearVelocity = direction.normalized * data.Speed;

            // 设置朝向
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0, 0, angle);
        }

        private void Update()
        {
            _currentLifeTime -= Time.deltaTime;
            if (_currentLifeTime <= 0)
            {
                ReturnToPool();
            }
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.CompareTag("Player")) return; // 忽略自己人

            if (collision.TryGetComponent<IDamageable>(out var target))
            {
                // 使用传进来的伤害
                target.TakeDamage(_runtimeDamage, transform.position);
            }

            ReturnToPool();
        }

        private void ReturnToPool()
        {
            if (_myPrefabCache != null)
                PoolManager.Instance.Despawn(_myPrefabCache, this);
            else
                Destroy(gameObject);
        }

        // ── IPoolable ──
        public void OnCreate() { }
        public void OnSpawn()
        {
            _currentLifeTime = _config.LifeTime;
            _rb.linearVelocity = Vector2.zero;
        }
        public void OnDespawn()
        {
            _rb.linearVelocity = Vector2.zero;
        }
    }
}