using System.Collections.Generic;
using UnityEngine;
using KeepAlive.Gameplay.Battle.Core;
using KeepAlive.Gameplay.Battle.Core.Input;

namespace KeepAlive.Gameplay.Battle.Entities
{
    [RequireComponent(typeof(PlayerStatus))]
    public class PlayerInteraction : MonoBehaviour
    {
        [SerializeField] private float _interactRadius = 1.5f;
        [SerializeField] private LayerMask _interactLayerMask;

        private PlayerStatus _playerStatus;
        private PlayerEquipment _playerEquipment;
        private IInteractable _nearestInteractable;
        private IInputProvider _inputProvider; 

        private readonly List<Collider2D> _results = new List<Collider2D>();
        private ContactFilter2D _contactFilter;

        private void Awake()
        {
            _playerStatus = GetComponent<PlayerStatus>();
            _playerEquipment = GetComponent<PlayerEquipment>();

            _contactFilter = new ContactFilter2D();
            _contactFilter.SetLayerMask(_interactLayerMask);
            _contactFilter.useTriggers = true;
        }

        public void SetupInput(IInputProvider inputProvider)
        {
            _inputProvider = inputProvider;
        }

        private void Update()
        {
            if (_inputProvider == null) return;

            FindNearestInteractable();

            if (_nearestInteractable != null && _inputProvider.InteractPressed)
            {
                _nearestInteractable.Interact(_playerStatus, _playerEquipment);
                _nearestInteractable = null;
            }
        }

        private void FindNearestInteractable()
        {
            _results.Clear();
            int count = Physics2D.OverlapCircle(transform.position, _interactRadius, _contactFilter, _results);
            _nearestInteractable = null;

            if (count == 0) return;

            for (int i = 0; i < count; i++)
            {
                if (_results[i].TryGetComponent<IInteractable>(out var interactable))
                {
                    _nearestInteractable = interactable;
                    break;
                }
            }
        }
    }
}