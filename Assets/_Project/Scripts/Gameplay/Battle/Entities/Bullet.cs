using KeepAlive.Framework.Audio;
using KeepAlive.Framework.Pool;
using KeepAlive.Gameplay.Battle.Core;
using KeepAlive.Gameplay.Battle.Data;
using KeepAlive.Gameplay.NetGame.Shared;
using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Entities
{
    public class Bullet : MonoBehaviour, IPoolable
    {       
        [Header("命中")]
        [SerializeField] private float _knockbackForce = 3f;
        private Rigidbody2D _rb;
        private float _currentLifeTime;
        private Bullet _myPrefabCache; // 用于对象池回收
        private float _runtimeDamage;// 新增：运行时伤害
        private int _remainingPierce; // 新增：剩余穿透次数
        private string _hitSoundKey;
        private SpriteRenderer _sr;   // 子弹外观渲染（换图用）

        // 新增字段
        public int OwnerId { get; private set; }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _sr = GetComponent<SpriteRenderer>();   // ← 新增
        }

        /// <summary>
        /// 现在的 Setup 极其干净，只需要方向，不需要管伤害了
        /// </summary>
        public void Setup(Vector2 direction, Bullet prefabCache, BulletData data, int ownerId = 0)
        {
            OwnerId = ownerId;
            _myPrefabCache = prefabCache;

            // 飞行外观：弹药提供则用弹药的，否则保留预制体默认图
            if (_sr != null && data.BulletSprite != null)
                _sr.sprite = data.BulletSprite;

            // 使用数据包里的数据
            _runtimeDamage = data.Damage;
            _currentLifeTime = data.LifeTime;
            _remainingPierce = data.PierceCount;
            _hitSoundKey = data.HitSoundKey;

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
                ReturnToPool();
            
        }


        /// <summary>
        /// 用于子弹的碰撞体检测并触发碰撞逻辑，这里是敌对生物扣血的调用根方法
        /// 由于实体需要实现IDamageable接口因此，这里直接得到接口并调用方法
        /// 此时调用链是敌对实体脚本中的具体实现如EnemyEntity的TakeDamage
        /// </summary>
        /// <param name="collision"></param>
        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.CompareTag("Player")) return; // 忽略自己人 

            // 区域/拾取物等纯 Trigger 不阻挡子弹（否则子弹一进区域就被回收）
            if (collision.isTrigger && !collision.TryGetComponent<IDamageable>(out _))
                return;


            // 击退（沿子弹飞行方向） 先击退（目标还活着，卡肉才有意义）
            if (collision.TryGetComponent<Rigidbody2D>(out var hitRb))
            {
                Vector2 dir = _rb.linearVelocity.normalized;
                hitRb.AddForce(dir * _knockbackForce, ForceMode2D.Impulse);
            }

            //再结算伤害（致死时 HandleDied 会 StopMove，顺手清掉刚施加的速度）
            if (collision.TryGetComponent<IDamageable>(out var target))
            {
                // 使用传进来的伤害
                target.TakeDamage(_runtimeDamage, transform.position);
            }
            PlayHitSound();
            // 穿透逻辑
            if (_remainingPierce > 0)
            {
                _remainingPierce--;
                return;   // 继续飞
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

        private void PlayHitSound()
        {
            if (string.IsNullOrEmpty(_hitSoundKey)) return;
            if (AudioManager.Instance == null) return;

            AudioManager.Instance.Play3DSFX(_hitSoundKey, transform.position);
        }
        // ── IPoolable ──
        public void OnCreate() { }
        public void OnSpawn()
        {
            _rb.linearVelocity = Vector2.zero;
            // 不再读 BulletConfigSO.LifeTime —— 全部由 Setup 的 BulletData 决定
        }
        public void OnDespawn()
        {
            _rb.linearVelocity = Vector2.zero;
        }
    }
}