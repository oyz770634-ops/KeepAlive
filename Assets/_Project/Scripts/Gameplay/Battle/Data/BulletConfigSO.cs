using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Data
{
    [CreateAssetMenu(fileName = "NewBulletConfig", menuName = "GameConfig/Battle/Bullet Config")]
    public class BulletConfigSO : ScriptableObject
    {
        public float Speed = 15f;
        
        public float LifeTime = 2f;
    }
}