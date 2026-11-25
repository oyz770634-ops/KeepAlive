using System;
using System.Collections.Generic;
using KeepAlive.Core;
using KeepAlive.Gameplay.Battle.Core;
using KeepAlive.Gameplay.Battle.Core.Input;
using KeepAlive.Gameplay.Battle.Event;
using UnityEngine;
using Logger = KeepAlive.Core.Logger;

namespace KeepAlive.Gameplay.Battle.Entities.Player
{
    /// <summary>玩家交互：维护附近可拾取物集合，F 拾取，E 交互（占位）</summary>
    [RequireComponent(typeof(PlayerStatus))]
    public class PlayerInteraction : MonoBehaviour
    {
        [SerializeField] private float _interactRadius = 1.5f;
        [SerializeField] private LayerMask _interactLayerMask;

        private PlayerStatus _playerStatus;
        private PlayerEquipment _playerEquipment;   // E 交互参数，门/箱实现后再用
        private PlayerInventory _inventory;
        private IInputProvider _inputProvider;

        private IInteractable _nearestInteractable; // 最近可交互物（门/箱，暂无实现者）
        private IPickupable _nearestPickup;         // 最近可拾取物（掉落物）

        private readonly List<IPickupable> _nearbyPickups = new();
        private string _lastPrompt = string.Empty;
        private readonly List<Collider2D> _results = new List<Collider2D>();
        private ContactFilter2D _contactFilter;

        /// <summary>附近可拾取物集合（右侧面板渲染用）</summary>
        public IReadOnlyList<IPickupable> NearbyPickups => _nearbyPickups;

        /// <summary>附近拾取物集合变化（面板刷新用）</summary>
        public event Action OnNearbyPickupsChanged;

        private void Awake()
        {
            _playerStatus = GetComponent<PlayerStatus>();
            _playerEquipment = GetComponent<PlayerEquipment>();
            _inventory = GetComponent<PlayerInventory>();

            _contactFilter = new ContactFilter2D();
            _contactFilter.SetLayerMask(_interactLayerMask);
            _contactFilter.useTriggers = true;

            if (_interactLayerMask == 0)
                Logger.Warning("Interaction", "交互层掩码为空，将无法拾取任何物品");
        }

        public void SetupInput(IInputProvider inputProvider)
        {
            _inputProvider = inputProvider;
        }

        private void Update()
        {
            if (_inputProvider == null) return;

            ScanNearby();

            // F：快速拾取最近目标
            if (_nearestPickup != null && _inputProvider.QuickPickupPressed)
                _nearestPickup.PickUp(_inventory);

            // E：交互（门/箱/NPC，暂无实现者，占位保留）
            if (_nearestInteractable != null && _inputProvider.InteractPressed)
                _nearestInteractable.Interact(_playerStatus, _playerEquipment);

            NotifyPromptChanged();
        }

        /// <summary>扫描附近目标，维护拾取集合与最近目标</summary>
        private void ScanNearby()
        {
            _results.Clear();
            int count = Physics2D.OverlapCircle(transform.position, _interactRadius, _contactFilter, _results);

            _nearestPickup = null;
            _nearestInteractable = null;

            bool changed = false;
            var previous = new HashSet<IPickupable>(_nearbyPickups);
            _nearbyPickups.Clear();

            for (int i = 0; i < count; i++)
            {
                if (_results[i].TryGetComponent<IPickupable>(out var pickup))
                {
                    _nearbyPickups.Add(pickup);
                    if (_nearestPickup == null) _nearestPickup = pickup;
                    if (!previous.Remove(pickup)) changed = true;
                }

                if (_nearestInteractable == null
                    && _results[i].TryGetComponent<IInteractable>(out var interactable))
                {
                    _nearestInteractable = interactable;
                }
            }

            if (previous.Count > 0) changed = true;
            if (changed) OnNearbyPickupsChanged?.Invoke();
        }

        /// <summary>合成提示：拾取提示优先，其次交互提示</summary>
        private void NotifyPromptChanged()
        {
            string prompt = _nearestPickup != null ? _nearestPickup.GetPrompt()
                          : _nearestInteractable != null ? _nearestInteractable.GetPrompt()
                          : string.Empty;

            if (prompt == _lastPrompt) return;
            _lastPrompt = prompt;
            EventBus.Publish(new InteractPromptChangedEvent { Prompt = prompt });
        }
    }
}