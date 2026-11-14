namespace KeepAlive.Gameplay.Battle.Core.AI
{
    public interface IEnemyState
    {
        void Enter();  // 进入该状态时触发（比如进入攻击状态时，可以播放拔刀动画）
        void Update(); // 每帧调用（比如追击状态每帧计算移动方向）
        void Exit();   // 退出该状态时触发（比如退出攻击状态时，重置冷却）
    }
}