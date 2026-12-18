using System;
using EvoSummon.Data.Cards;
using UnityEngine;

namespace EvoSummon.UI.HUD
{
    /// <summary>
    /// Manages the active 4-card hand UI bar and forwards slot drop events
    /// with symmetric lifecycle subscriptions and 0 B steady-state allocations.
    /// </summary>
    public sealed class HandHudBehaviour : MonoBehaviour
    {
        [SerializeField] private CardSlotView[] _slots = null;

        public event Action<int, Vector2> OnCardDropped;

        private Action<int, Vector2> _handleSlotDroppedDelegate;

        public int SlotCount => _slots != null ? _slots.Length : 0;

        private void Awake()
        {
            _handleSlotDroppedDelegate = HandleSlotDropped;
            if (_slots == null) return;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] != null) _slots[i].Initialize(i);
            }
        }

        private void OnEnable()
        {
            if (_slots == null) return;
            if (_handleSlotDroppedDelegate == null) _handleSlotDroppedDelegate = HandleSlotDropped;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] != null) _slots[i].OnCardDropped += _handleSlotDroppedDelegate;
            }
        }

        private void OnDisable()
        {
            if (_slots == null || _handleSlotDroppedDelegate == null) return;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] != null) _slots[i].OnCardDropped -= _handleSlotDroppedDelegate;
            }
        }

        private void OnDestroy()
        {
            OnCardDropped = null;
            _handleSlotDroppedDelegate = null;
        }

        public void SetSlot(int slotIndex, CardDefinitionSO card, bool affordable)
        {
            if (_slots == null || slotIndex < 0 || slotIndex >= _slots.Length) return;
            CardSlotView slot = _slots[slotIndex];
            if (slot != null) slot.Bind(card, affordable);
        }

        private void HandleSlotDropped(int slotIndex, Vector2 screenPos) => OnCardDropped?.Invoke(slotIndex, screenPos);
    }
}
