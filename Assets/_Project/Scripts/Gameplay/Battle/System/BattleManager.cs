using System.Threading.Tasks;
using UnityEngine;
using KeepAlive.Core;
using KeepAlive.Gameplay.Battle.Event;
using Logger = KeepAlive.Core.Logger;

namespace KeepAlive.Gameplay.Battle.System
{
    public class BattleManager : MonoBehaviour
    {
        private float _battleStartTime;
        private bool _isBattleOver = false;

        private void Awake()
        {
            _battleStartTime = Time.time;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
        }

        private void OnPlayerDied(PlayerDiedEvent evt)
        {
            // 防止重复触发（比如玩家被同时咬死两次）
            if (_isBattleOver) return;
            _isBattleOver = true;

            Logger.Info("BattleManager", "玩家已死亡，等待 2 秒后触发结算...");

            // 启动延迟结算协程
            _ = DelayedGameOver();
        }

        private async Task DelayedGameOver()
        {
            // 等待 2 秒，给死亡动画或慢动作特效留出表现时间
            await Task.Delay(2000);

            float survivalTime = Time.time - _battleStartTime;

            Logger.Info("BattleManager", $"战斗结束，总存活时间: {survivalTime:F1} 秒");

            // 发出全局游戏结束事件
            EventBus.Publish(new GameOverEvent { SurvivalTime = survivalTime });
        }
    }
}