using KeepAlive.Core;
using KeepAlive.Gameplay.Battle.Core;
using KeepAlive.Gameplay.Battle.Data.Item;
using KeepAlive.Gameplay.Battle.Entities.Player;
using KeepAlive.Gameplay.Battle.Event;
using UnityEngine;
using UnityEngine.Events;

namespace KeepAlive.Gameplay.Battle.Entities
{
    /// <summary>
    /// 出口船只：E 逐个交付指定物资（木板），交满触发出发。
    /// 出发通过 LevelCompletedEvent 解耦——当前绑结算，未来绑切场景，本类不改。
    /// </summary>
    public class Boat : MonoBehaviour, IInteractable
    {
        [Header("需求")]
        [SerializeField] private BaseItemConfigSO _requiredItem;   // 需要的物资（木板）
        [SerializeField] private int _requiredAmount = 3;          // 需要总数

        [Header("事件（动画/音效监听）")]
        public UnityEvent OnPartDelivered;   // 每交付一个触发

        private int _delivered;   // 已交付数量

        /// <summary>交互提示（含进度）。上游：PlayerInteraction.NotifyPromptChanged；下游：无</summary>
        public string GetPrompt()
        {
            if (_requiredItem == null) return string.Empty;
            return $"[E] 交付 {_requiredItem.ItemName} ({_delivered}/{_requiredAmount})";
        }

        /// <summary>E 交互：交 1 个物资，交满触发出发。上游：PlayerInteraction.Update；下游：PlayerInventory.ConsumeByConfig / OnPartDelivered / LevelCompletedEvent</summary>
        public void Interact(PlayerStatus playerStatus, PlayerEquipment equipment)
        {
            if (_requiredItem == null || _delivered >= _requiredAmount) return;

            var inventory = playerStatus.GetComponent<PlayerInventory>();
            if (inventory == null) return;

            if (!inventory.ConsumeByConfig(_requiredItem, 1))
            {
                EventBus.Publish(new GameplayToastEvent { Message = $"缺少 {_requiredItem.ItemName}" });
                return;
            }

            _delivered++;
            OnPartDelivered?.Invoke();

            if (_delivered >= _requiredAmount)
            {
                EventBus.Publish(new LevelCompletedEvent());
            }
        }
    }
}