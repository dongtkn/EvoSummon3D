using System;
using System.Collections.Generic;

namespace EvoSummon.Core.Cards
{
    public sealed class DeckSystem
    {
        public const int EmptySlotCardId = -1;

        private readonly int[] _hand;
        private readonly List<int> _templateDeck;
        private readonly List<int> _drawPile;
        private readonly List<int> _discardPile;
        private readonly int _seed;
        private Random _random;

        public int HandSize => _hand.Length;

        public int DrawPileCount => _drawPile.Count;

        public int DiscardPileCount => _discardPile.Count;

        public DeckSystem(int handSize = 4, int seed = 0)
        {
            if (handSize <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(handSize), "Hand size must be greater than zero.");
            }

            int initialCapacity = Math.Max(handSize * 4, 16);
            _hand = new int[handSize];
            for (int i = 0; i < _hand.Length; i++) { _hand[i] = EmptySlotCardId; }

            _templateDeck = new List<int>(initialCapacity);
            _drawPile = new List<int>(initialCapacity);
            _discardPile = new List<int>(initialCapacity);
            _seed = seed;
            _random = new Random(seed);
        }

        public void Initialize(IReadOnlyList<int> deckCardIds)
        {
            if (deckCardIds == null) { throw new ArgumentNullException(nameof(deckCardIds)); }

            int count = deckCardIds.Count;
            if (count == 0)
            {
                throw new ArgumentException("Deck must contain at least one card ID.", nameof(deckCardIds));
            }

            _templateDeck.Clear();
            if (_templateDeck.Capacity < count) { _templateDeck.Capacity = count; }
            if (_drawPile.Capacity < count) { _drawPile.Capacity = count; }
            if (_discardPile.Capacity < count) { _discardPile.Capacity = count; }

            for (int i = 0; i < count; i++) { _templateDeck.Add(deckCardIds[i]); }
            Reset();
        }

        public void Reset()
        {
            _random = new Random(_seed);
            _drawPile.Clear();
            _discardPile.Clear();

            for (int i = 0; i < _templateDeck.Count; i++) { _drawPile.Add(_templateDeck[i]); }
            Shuffle(_drawPile);

            for (int i = 0; i < _hand.Length; i++) { DrawToHandSlot(i); }
        }

        public int GetHandCardId(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _hand.Length) { return EmptySlotCardId; }
            return _hand[slotIndex];
        }

        public bool TryPlayHandSlot(int slotIndex, out int playedCardId)
        {
            if (slotIndex < 0 || slotIndex >= _hand.Length)
            {
                playedCardId = EmptySlotCardId;
                return false;
            }

            int cardId = _hand[slotIndex];
            if (cardId == EmptySlotCardId)
            {
                playedCardId = EmptySlotCardId;
                return false;
            }

            playedCardId = cardId;
            _discardPile.Add(cardId);

            if (_drawPile.Count == 0 && _discardPile.Count > 0)
            {
                for (int i = 0; i < _discardPile.Count; i++) { _drawPile.Add(_discardPile[i]); }
                _discardPile.Clear();
                Shuffle(_drawPile);
            }

            DrawToHandSlot(slotIndex);
            return true;
        }

        private void DrawToHandSlot(int slotIndex)
        {
            if (_drawPile.Count > 0)
            {
                int lastIndex = _drawPile.Count - 1;
                _hand[slotIndex] = _drawPile[lastIndex];
                _drawPile.RemoveAt(lastIndex);
            }
            else
            {
                _hand[slotIndex] = EmptySlotCardId;
            }
        }

        private void Shuffle(List<int> pile)
        {
            for (int i = pile.Count - 1; i > 0; i--)
            {
                int swapIndex = _random.Next(i + 1);
                int temp = pile[i];
                pile[i] = pile[swapIndex];
                pile[swapIndex] = temp;
            }
        }
    }
}
