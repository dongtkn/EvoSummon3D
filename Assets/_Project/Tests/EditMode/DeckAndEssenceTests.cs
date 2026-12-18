using System;
using EvoSummon.Core.Cards;
using NUnit.Framework;
#if UNITY_EDITOR
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
#endif

namespace EvoSummon.Tests.EditMode
{
    [TestFixture]
    public sealed class DeckAndEssenceTests
    {
        private readonly int[] _standardEightCardDeck = { 101, 102, 103, 104, 105, 106, 107, 108 };

        private DeckSystem _steadyDeck;
        private EssenceResource _steadyEssence;
        private TestDelegate _cachedCycleDelegate;
        private int _sinkChecksum;

        [Test]
        public void DeckSystem_SameSeedAndReset_ProducesDeterministicSequences()
        {
            DeckSystem deckA = new DeckSystem(handSize: 4, seed: 1337);
            DeckSystem deckB = new DeckSystem(handSize: 4, seed: 1337);
            deckA.Initialize(_standardEightCardDeck);
            deckB.Initialize(_standardEightCardDeck);

            int[] firstRun = new int[12];
            int[] secondRun = new int[12];
            for (int i = 0; i < 12; i++)
            {
                int slot = i & 3;
                Assert.IsTrue(deckA.TryPlayHandSlot(slot, out firstRun[i]));
                Assert.IsTrue(deckB.TryPlayHandSlot(slot, out secondRun[i]));
            }

            CollectionAssert.AreEqual(firstRun, secondRun);

            deckA.Reset();
            int[] resetRun = new int[12];
            for (int i = 0; i < 12; i++) { Assert.IsTrue(deckA.TryPlayHandSlot(i & 3, out resetRun[i])); }

            CollectionAssert.AreEqual(firstRun, resetRun);
        }

        [Test]
        public void DeckSystem_FourCardHandCycle_AutoReshufflesDiscardWhenDrawEmpties()
        {
            DeckSystem deck = new DeckSystem(handSize: 4, seed: 77);
            deck.Initialize(_standardEightCardDeck);

            Assert.AreEqual(4, deck.HandSize);
            Assert.AreEqual(4, deck.DrawPileCount);
            Assert.AreEqual(0, deck.DiscardPileCount);

            for (int i = 0; i < 4; i++)
            {
                Assert.AreNotEqual(DeckSystem.EmptySlotCardId, deck.GetHandCardId(i));
                Assert.IsTrue(deck.TryPlayHandSlot(i, out int played));
                Assert.Greater(played, 0);
            }

            Assert.AreEqual(0, deck.DrawPileCount);
            Assert.AreEqual(4, deck.DiscardPileCount);

            Assert.IsTrue(deck.TryPlayHandSlot(0, out int fifthPlayed));
            Assert.Greater(fifthPlayed, 0);
            Assert.AreNotEqual(DeckSystem.EmptySlotCardId, deck.GetHandCardId(0));
            Assert.AreEqual(4, deck.DrawPileCount);
            Assert.AreEqual(0, deck.DiscardPileCount);
        }

        [Test]
        public void DeckSystem_InvalidInputsAndFourCardDeck_HandleEdgesCleanly()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new DeckSystem(handSize: 0, seed: 1));

            DeckSystem deck = new DeckSystem(handSize: 4, seed: 5);
            Assert.AreEqual(DeckSystem.EmptySlotCardId, deck.GetHandCardId(-1));
            Assert.AreEqual(DeckSystem.EmptySlotCardId, deck.GetHandCardId(4));
            Assert.IsFalse(deck.TryPlayHandSlot(0, out int uninitializedPlayed));
            Assert.AreEqual(DeckSystem.EmptySlotCardId, uninitializedPlayed);
            Assert.Throws<ArgumentNullException>(() => deck.Initialize(null));
            Assert.Throws<ArgumentException>(() => deck.Initialize(Array.Empty<int>()));

            deck.Initialize(new[] { 10, 20, 30, 40 });
            Assert.AreEqual(0, deck.DrawPileCount);
            Assert.IsTrue(deck.TryPlayHandSlot(2, out int played));
            Assert.AreNotEqual(DeckSystem.EmptySlotCardId, played);
            Assert.AreEqual(played, deck.GetHandCardId(2));
        }

        [Test]
        public void EssenceResource_FractionalTickAndCap_AccumulatesAndZeroesRemainderAtMax()
        {
            EssenceResource essence = new EssenceResource(maxEssence: 10, startingEssence: 4, regenPerTick: 0.05f);
            Assert.AreEqual(4, essence.Current);
            Assert.AreEqual(0.4f, essence.Normalized, 1e-5f);

            for (int tick = 1; tick < 20; tick++)
            {
                Assert.IsFalse(essence.Tick());
                Assert.AreEqual(4, essence.Current);
            }

            Assert.IsTrue(essence.Tick());
            Assert.AreEqual(5, essence.Current);

            EssenceResource capTest = new EssenceResource(maxEssence: 5, startingEssence: 4, regenPerTick: 0.5f);
            Assert.IsFalse(capTest.Tick());
            Assert.IsTrue(capTest.Tick());
            Assert.AreEqual(5, capTest.Current);

            for (int i = 0; i < 5; i++)
            {
                Assert.IsFalse(capTest.Tick());
                Assert.AreEqual(5, capTest.Current);
            }

            Assert.IsTrue(capTest.TrySpend(1));
            Assert.AreEqual(4, capTest.Current);
            Assert.IsFalse(capTest.Tick());
            Assert.IsTrue(capTest.Tick());
            Assert.AreEqual(5, capTest.Current);
        }

        [Test]
        public void EssenceResource_SpendAndReset_EnforceBoundsAndRestoreState()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new EssenceResource(maxEssence: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new EssenceResource(maxEssence: 10, regenPerTick: -0.1f));

            EssenceResource clampedHigh = new EssenceResource(maxEssence: 10, startingEssence: 25, regenPerTick: 0.5f);
            Assert.AreEqual(10, clampedHigh.Current);

            EssenceResource essence = new EssenceResource(maxEssence: 10, startingEssence: 4, regenPerTick: 0.5f);
            Assert.IsFalse(essence.CanSpend(-1));
            Assert.IsFalse(essence.TrySpend(-1));
            Assert.IsFalse(essence.CanSpend(5));
            Assert.IsFalse(essence.TrySpend(5));
            Assert.AreEqual(4, essence.Current);

            Assert.IsFalse(essence.Tick());
            Assert.AreEqual(4, essence.Current);
            Assert.IsTrue(essence.TrySpend(3));
            Assert.AreEqual(1, essence.Current);

            essence.Reset();
            Assert.AreEqual(4, essence.Current);
            Assert.IsFalse(essence.Tick());
            Assert.IsTrue(essence.Tick());
            Assert.AreEqual(5, essence.Current);
        }

        [Test]
        public void SteadyStateCardCycle_AllocatesZeroBytes()
        {
            _steadyDeck = new DeckSystem(handSize: 4, seed: 42);
            _steadyDeck.Initialize(_standardEightCardDeck);
            _steadyEssence = new EssenceResource(maxEssence: 10, startingEssence: 6, regenPerTick: 0.25f);
            _cachedCycleDelegate = ExecuteSteadyStateCardCycle;

            for (int warmup = 0; warmup < 10; warmup++) { ExecuteSteadyStateCardCycle(); }

#if UNITY_EDITOR
            Assert.That(_cachedCycleDelegate, Is.Not.AllocatingGCMemory());
#else
            long before = GC.GetAllocatedBytesForCurrentThread();
            ExecuteSteadyStateCardCycle();
            long delta = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0L, delta);
#endif
            Assert.AreNotEqual(int.MinValue, _sinkChecksum);
        }

        private void ExecuteSteadyStateCardCycle()
        {
            int sum = 0;
            for (int tick = 0; tick < 20; tick++)
            {
                if (_steadyEssence.Tick()) { sum += 1; }
                if ((tick & 3) == 0 && _steadyEssence.CanSpend(1))
                {
                    _steadyEssence.TrySpend(1);
                    if (_steadyDeck.TryPlayHandSlot(tick & 3, out int cardId)) { sum += cardId; }
                }
            }

            _sinkChecksum = sum;
        }
    }
}
