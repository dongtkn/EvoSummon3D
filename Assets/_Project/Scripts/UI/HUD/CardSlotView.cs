using System;
using EvoSummon.Data.Cards;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EvoSummon.UI.HUD
{
    /// <summary>
    /// Individual uGUI card slot handling card binding and pointer drag-and-drop
    /// onto the arena without referencing Presentation assemblies.
    /// </summary>
    public sealed class CardSlotView : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("UI References")]
        [SerializeField] private TMP_Text _titleText = null;
        [SerializeField] private TMP_Text _costText = null;
        [SerializeField] private Image _backgroundImage = null;
        [SerializeField] private Color _unaffordableTint = new Color(0.45f, 0.45f, 0.45f, 0.85f);

        public event Action<int, Vector2> OnCardDropped;

        private CardDefinitionSO _boundCard;
        private int _slotIndex = -1;
        private bool _hasBoundState;
        private bool _hasCard;
        private bool _isAffordable;
        private bool _isDragging;

        private void OnDisable() => _isDragging = false;

        private void OnDestroy()
        {
            OnCardDropped = null;
            _boundCard = null;
        }

        public void Initialize(int slotIndex) => _slotIndex = slotIndex;

        public void Bind(CardDefinitionSO card, bool affordable)
        {
            bool hasCard = card != null;
            bool effectiveAffordable = hasCard && affordable;
            if (_hasBoundState && ReferenceEquals(_boundCard, card) && _isAffordable == effectiveAffordable) return;

            bool cardChanged = !_hasBoundState || !ReferenceEquals(_boundCard, card);
            _hasBoundState = true;
            _boundCard = card;
            _hasCard = hasCard;
            _isAffordable = effectiveAffordable;

            if (!hasCard)
            {
                _isDragging = false;
                if (_titleText != null) _titleText.SetText(string.Empty);
                if (_costText != null) _costText.SetText(string.Empty);
                if (_backgroundImage != null) _backgroundImage.color = _unaffordableTint;
                return;
            }

            if (cardChanged)
            {
                if (_titleText != null) _titleText.text = card.DisplayName;
                if (_costText != null) _costText.SetText("{0}", (float)card.EssenceCost);
            }

            if (_backgroundImage != null) _backgroundImage.color = affordable ? card.CardColor : _unaffordableTint;
        }

        public void OnPointerDown(PointerEventData eventData) => _isDragging = _hasCard && eventData != null;

        public void OnDrag(PointerEventData eventData)
        {
            if (!_hasCard || !_isDragging) return;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            bool wasDragging = _isDragging;
            _isDragging = false;
            if (!wasDragging || !_hasCard || eventData == null || !eventData.dragging) return;
            if (eventData.pointerCurrentRaycast.gameObject != null) return;
            OnCardDropped?.Invoke(_slotIndex, eventData.position);
        }
    }
}
