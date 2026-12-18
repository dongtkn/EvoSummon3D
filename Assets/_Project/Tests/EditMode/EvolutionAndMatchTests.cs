using System;
using EvoSummon.Core.Commands;
using EvoSummon.Core.Evolution;
using EvoSummon.Core.Match;
using EvoSummon.Core.Simulation;
using EvoSummon.Core.Stats;
using NUnit.Framework;

namespace EvoSummon.Tests.EditMode
{
    [TestFixture]
    public sealed class EvolutionAndMatchTests
    {
        private int _lastSlotIndex;
        private SimVector2 _lastTargetPos;
        private int _lastTargetUnitId;
        private PlayCardCommand _lastExecutedCommand;
        private int _commandExecutionCount;

        [Test]
        public void EvolutionResolver_ResolvesT1ToT2ToT3_AndBlocksBeyondT3()
        {
            EvolutionResolver resolver = new EvolutionResolver(initialCapacity: 8);
            StatModifier t2Bonus = new StatModifier(40, 8, 0.5f, 1.2f, 1.15f, 1.05f);
            StatModifier t3Bonus = new StatModifier(90, 18, 1.0f, 1.5f, 1.4f, 1.1f);

            resolver.RegisterRule(archetypeId: 1, fromTier: 1, catalystId: 10, toTier: 2, bonus: t2Bonus);
            resolver.RegisterRule(archetypeId: 1, fromTier: 2, catalystId: 20, toTier: 3, bonus: t3Bonus);

            Assert.IsTrue(resolver.TryResolve(1, 1, 10, out int tierAfterT1, out StatModifier resolvedT2));
            Assert.AreEqual(2, tierAfterT1);
            Assert.AreEqual(40, resolvedT2.FlatHealth);
            Assert.AreEqual(1.15f, resolvedT2.DamageMultiplier, 1e-5f);

            Assert.IsTrue(resolver.TryResolve(1, tierAfterT1, 20, out int tierAfterT2, out StatModifier resolvedT3));
            Assert.AreEqual(3, tierAfterT2);
            Assert.AreEqual(90, resolvedT3.FlatHealth);
            Assert.AreEqual(1.4f, resolvedT3.DamageMultiplier, 1e-5f);

            Assert.IsFalse(resolver.TryResolve(1, tierAfterT2, 20, out int blockedTier, out StatModifier blockedBonus));
            Assert.AreEqual(3, blockedTier);
            Assert.AreEqual(0, blockedBonus.FlatHealth);
            Assert.AreEqual(1f, blockedBonus.HealthMultiplier, 1e-5f);
        }

        [Test]
        public void EvolutionResolver_RejectsWrongCatalystAndInvalidRuleTiers()
        {
            EvolutionResolver resolver = new EvolutionResolver();
            StatModifier bonus = new StatModifier(25, 5, 0f, 1.1f, 1.1f, 1f);
            resolver.RegisterRule(archetypeId: 2, fromTier: 1, catalystId: 30, toTier: 2, bonus: bonus);

            Assert.IsFalse(resolver.TryResolve(2, 1, catalystId: 99, out int nextTier, out StatModifier outBonus));
            Assert.AreEqual(1, nextTier);
            Assert.AreEqual(0, outBonus.FlatHealth);
            Assert.AreEqual(1f, outBonus.DamageMultiplier, 1e-5f);

            Assert.IsFalse(resolver.TryResolve(archetypeId: 999, 1, 30, out int wrongArchetypeTier, out _));
            Assert.AreEqual(1, wrongArchetypeTier);

            Assert.Throws<ArgumentOutOfRangeException>(() => resolver.RegisterRule(1, 0, 10, 2, bonus));
            Assert.Throws<ArgumentOutOfRangeException>(() => resolver.RegisterRule(1, 3, 10, 3, bonus));
            Assert.Throws<ArgumentOutOfRangeException>(() => resolver.RegisterRule(1, 1, 10, 4, bonus));
            Assert.Throws<ArgumentOutOfRangeException>(() => resolver.RegisterRule(1, 2, 10, 2, bonus));

            resolver.Clear();
            Assert.IsFalse(resolver.TryResolve(2, 1, 30, out _, out _));
        }

        [Test]
        public void StatModifier_Apply_HandlesPositiveClampAndMultiplierFallbacks()
        {
            Assert.AreEqual(150f, StatModifier.Apply(100f, 25f, 1.2f), 1e-4f);
            Assert.AreEqual(0f, StatModifier.Apply(10f, -50f, 2f), 1e-4f);
            Assert.AreEqual(50f, StatModifier.Apply(40f, 10f, 0f), 1e-4f);
            Assert.AreEqual(50f, StatModifier.Apply(40f, 10f, -1.5f), 1e-4f);
            Assert.AreEqual(50f, StatModifier.Apply(40f, 10f, float.NaN), 1e-4f);

            StatModifier identity = StatModifier.Identity;
            Assert.AreEqual(80f, StatModifier.Apply(80f, identity.FlatHealth, identity.HealthMultiplier), 1e-4f);
        }

        [Test]
        public void MatchStateTracker_VictoryDefeatAndReset_FireEndEventOncePerMatch()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new MatchStateTracker(0, 100));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MatchStateTracker(100, -5));

            MatchStateTracker tracker = new MatchStateTracker(initialPlayerNexusHp: 500, initialEnemyNexusHp: 400);
            int endedCount = 0;
            MatchPhase lastEndedPhase = MatchPhase.Playing;
            tracker.OnMatchEnded += phase =>
            {
                endedCount++;
                lastEndedPhase = phase;
            };

            tracker.DamageEnemyNexus(0);
            tracker.DamageEnemyNexus(-25);
            Assert.AreEqual(400, tracker.EnemyNexusHp);
            Assert.AreEqual(MatchPhase.Playing, tracker.Phase);

            tracker.DamageEnemyNexus(150);
            Assert.AreEqual(250, tracker.EnemyNexusHp);
            Assert.AreEqual(0, endedCount);

            tracker.DamageEnemyNexus(999);
            tracker.DamageEnemyNexus(50);
            tracker.DamagePlayerNexus(999);
            Assert.AreEqual(0, tracker.EnemyNexusHp);
            Assert.AreEqual(500, tracker.PlayerNexusHp);
            Assert.AreEqual(MatchPhase.Victory, tracker.Phase);
            Assert.AreEqual(MatchPhase.Victory, lastEndedPhase);
            Assert.AreEqual(1, endedCount);

            tracker.Reset();
            Assert.AreEqual(MatchPhase.Playing, tracker.Phase);
            Assert.AreEqual(500, tracker.PlayerNexusHp);
            Assert.AreEqual(400, tracker.EnemyNexusHp);

            tracker.DamagePlayerNexus(600);
            tracker.DamagePlayerNexus(100);
            Assert.AreEqual(0, tracker.PlayerNexusHp);
            Assert.AreEqual(MatchPhase.Defeat, tracker.Phase);
            Assert.AreEqual(MatchPhase.Defeat, lastEndedPhase);
            Assert.AreEqual(2, endedCount);
        }

        [Test]
        public void PlayCardCommand_ExecutesAndReconfiguresInsideCommandQueue()
        {
            Assert.Throws<ArgumentNullException>(() => new PlayCardCommand(null));

            CommandQueue queue = new CommandQueue(8);
            PlayCardCommand command = new PlayCardCommand(RecordCardExecution);
            _commandExecutionCount = 0;

            SimVector2 firstTarget = new SimVector2(3.5f, -4.0f);
            command.Configure(scheduledTick: 5, handSlotIndex: 2, targetPos: firstTarget, targetUnitId: 42);
            queue.Enqueue(command, currentTick: 3);

            Assert.AreEqual(0, queue.ProcessTick(4));
            Assert.AreEqual(1, queue.ProcessTick(5));
            Assert.AreEqual(1, _commandExecutionCount);
            Assert.AreEqual(2, _lastSlotIndex);
            Assert.AreEqual(firstTarget, _lastTargetPos);
            Assert.AreEqual(42, _lastTargetUnitId);
            Assert.AreSame(command, _lastExecutedCommand);

            SimVector2 secondTarget = new SimVector2(-1.25f, 6.75f);
            command.Configure(scheduledTick: 8, handSlotIndex: 0, targetPos: secondTarget, targetUnitId: -1);
            queue.Enqueue(command, currentTick: 5);

            Assert.AreEqual(1, queue.ProcessTick(8));
            Assert.AreEqual(2, _commandExecutionCount);
            Assert.AreEqual(0, _lastSlotIndex);
            Assert.AreEqual(secondTarget, _lastTargetPos);
            Assert.AreEqual(-1, _lastTargetUnitId);
        }

        private void RecordCardExecution(
            int handSlotIndex,
            SimVector2 targetPos,
            int targetUnitId,
            PlayCardCommand command)
        {
            _commandExecutionCount++;
            _lastSlotIndex = handSlotIndex;
            _lastTargetPos = targetPos;
            _lastTargetUnitId = targetUnitId;
            _lastExecutedCommand = command;
        }
    }
}
