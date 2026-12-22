using System;
using System.Collections.Generic;
using EvoSummon.Core.Combat;
using EvoSummon.Core.Match;
using EvoSummon.Core.Simulation;
using EvoSummon.Core.Stats;
using NUnit.Framework;
#if UNITY_EDITOR
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
#endif

namespace EvoSummon.Tests.EditMode
{
    public sealed class CombatSimulationTests
    {
        private static CombatUnitState CreateUnit(
            int id,
            TeamId team,
            AttackKind kind,
            SimVector2 pos,
            int hp = 100,
            int dmg = 25,
            float detect = 6f,
            float range = 1.5f,
            float aoe = 0f,
            float projSpeed = 10f,
            int cooldown = 10)
        {
            return new CombatUnitState(id, team, kind, pos, hp, hp, dmg, detect, range, aoe, projSpeed, cooldown, 0, -1, true);
        }

        [Test]
        public void MeleeCombat_DealsDamageAndDefersDeathSwapRemove()
        {
            CombatSimulation sim = new CombatSimulation();
            SpatialHashGrid grid = new SpatialHashGrid(2f);
            MatchStateTracker match = new MatchStateTracker(100, 100);
            List<CombatEvent> events = new List<CombatEvent>(16);

            sim.AddUnit(CreateUnit(1, TeamId.Player, AttackKind.Melee, new SimVector2(0f, 0f), hp: 100, dmg: 60));
            sim.AddUnit(CreateUnit(2, TeamId.Enemy, AttackKind.Melee, new SimVector2(1f, 0f), hp: 50, dmg: 10));

            grid.Clear();
            grid.Insert(1, new SimVector2(0f, 0f));
            grid.Insert(2, new SimVector2(1f, 0f));

            sim.Tick(0, grid, match, events);

            Assert.That(sim.UnitCount, NUnit.Framework.Is.EqualTo(1));
            Assert.That(sim.TryGetUnit(1, out _), NUnit.Framework.Is.True);
            Assert.That(sim.TryGetUnit(2, out _), NUnit.Framework.Is.False);
            Assert.That(events.Exists(e => e.Kind == CombatEventKind.UnitDamaged && e.TargetUnitId == 2 && e.Amount == 60), NUnit.Framework.Is.True);
            Assert.That(events.Exists(e => e.Kind == CombatEventKind.UnitDied && e.TargetUnitId == 2), NUnit.Framework.Is.True);
        }

        [Test]
        public void ProjectileAttack_EmitsProjectileFiredAndUnitDamaged()
        {
            CombatSimulation sim = new CombatSimulation();
            SpatialHashGrid grid = new SpatialHashGrid(2f);
            MatchStateTracker match = new MatchStateTracker(100, 100);
            List<CombatEvent> events = new List<CombatEvent>(16);

            sim.AddUnit(CreateUnit(1, TeamId.Player, AttackKind.Projectile, new SimVector2(0f, 0f), hp: 100, dmg: 30, range: 5f, projSpeed: 15f));
            sim.AddUnit(CreateUnit(2, TeamId.Enemy, AttackKind.Melee, new SimVector2(3f, 0f), hp: 100, dmg: 10, detect: 1f));

            grid.Clear();
            grid.Insert(1, new SimVector2(0f, 0f));
            grid.Insert(2, new SimVector2(3f, 0f));

            sim.Tick(0, grid, match, events);

            Assert.That(events.Exists(e => e.Kind == CombatEventKind.ProjectileFired && e.SourceUnitId == 1 && e.ProjectileSpeed == 15f), NUnit.Framework.Is.True);
            Assert.That(events.Exists(e => e.Kind == CombatEventKind.UnitDamaged && e.TargetUnitId == 2 && e.Amount == 30), NUnit.Framework.Is.True);
            Assert.That(sim.TryGetUnit(2, out CombatUnitState enemy), NUnit.Framework.Is.True);
            Assert.That(enemy.CurrentHp, NUnit.Framework.Is.EqualTo(70));
        }

        [Test]
        public void AreaOfEffectAttack_DamagesOnlyEnemiesInRadius()
        {
            CombatSimulation sim = new CombatSimulation();
            SpatialHashGrid grid = new SpatialHashGrid(2f);
            MatchStateTracker match = new MatchStateTracker(100, 100);
            List<CombatEvent> events = new List<CombatEvent>(16);

            sim.AddUnit(CreateUnit(1, TeamId.Player, AttackKind.AreaOfEffect, new SimVector2(0f, 0f), hp: 100, dmg: 20, range: 5f, aoe: 2.5f));
            sim.AddUnit(CreateUnit(2, TeamId.Player, AttackKind.Melee, new SimVector2(2.5f, 0f), hp: 100, dmg: 0, detect: 0.1f));
            sim.AddUnit(CreateUnit(3, TeamId.Enemy, AttackKind.Melee, new SimVector2(3f, 0f), hp: 100, dmg: 0, detect: 0.1f));
            sim.AddUnit(CreateUnit(4, TeamId.Enemy, AttackKind.Melee, new SimVector2(4f, 0f), hp: 100, dmg: 0, detect: 0.1f));

            grid.Clear();
            grid.Insert(1, new SimVector2(0f, 0f));
            grid.Insert(2, new SimVector2(2.5f, 0f));
            grid.Insert(3, new SimVector2(3f, 0f));
            grid.Insert(4, new SimVector2(4f, 0f));

            sim.Tick(0, grid, match, events);

            sim.TryGetUnit(2, out CombatUnitState ally);
            sim.TryGetUnit(3, out CombatUnitState enemy1);
            sim.TryGetUnit(4, out CombatUnitState enemy2);

            Assert.That(ally.CurrentHp, NUnit.Framework.Is.EqualTo(100));
            Assert.That(enemy1.CurrentHp, NUnit.Framework.Is.EqualTo(80));
            Assert.That(enemy2.CurrentHp, NUnit.Framework.Is.EqualTo(80));
        }

        [Test]
        public void ApplyEvolution_ScalesHpAndDamage()
        {
            CombatSimulation sim = new CombatSimulation();
            sim.AddUnit(CreateUnit(1, TeamId.Player, AttackKind.Melee, new SimVector2(0f, 0f), hp: 100, dmg: 20));
            StatModifier bonus = new StatModifier(50, 10, 0f, 1.5f, 2f, 1f);

            bool applied = sim.ApplyEvolution(1, bonus);
            Assert.That(applied, NUnit.Framework.Is.True);
            sim.TryGetUnit(1, out CombatUnitState unit);
            Assert.That(unit.MaxHp, NUnit.Framework.Is.EqualTo(225));
            Assert.That(unit.CurrentHp, NUnit.Framework.Is.EqualTo(225));
            Assert.That(unit.AttackDamage, NUnit.Framework.Is.EqualTo(60));
        }

        [Test]
        public void NexusDamage_TriggersVictoryAndDefeat()
        {
            CombatSimulation sim = new CombatSimulation(playerNexusX: -10f, enemyNexusX: 10f, nexusAttackRange: 2f);
            SpatialHashGrid grid = new SpatialHashGrid(2f);
            MatchStateTracker match = new MatchStateTracker(50, 50);
            List<CombatEvent> events = new List<CombatEvent>(16);

            sim.AddUnit(CreateUnit(1, TeamId.Player, AttackKind.Melee, new SimVector2(9f, 0f), hp: 100, dmg: 50));
            grid.Clear();
            grid.Insert(1, new SimVector2(9f, 0f));
            sim.Tick(0, grid, match, events);
            Assert.That(match.Phase, NUnit.Framework.Is.EqualTo(MatchPhase.Victory));

            sim.Clear();
            match.Reset();
            sim.AddUnit(CreateUnit(2, TeamId.Enemy, AttackKind.Melee, new SimVector2(-9f, 0f), hp: 100, dmg: 50));
            grid.Clear();
            grid.Insert(2, new SimVector2(-9f, 0f));
            sim.Tick(0, grid, match, events);
            Assert.That(match.Phase, NUnit.Framework.Is.EqualTo(MatchPhase.Defeat));
        }

        [Test]
        public void SteadyStateCombatTick_AllocatesZeroBytes()
        {
            CombatSimulation sim = new CombatSimulation();
            SpatialHashGrid grid = new SpatialHashGrid(2f, 64);
            MatchStateTracker match = new MatchStateTracker(10000, 10000);
            List<CombatEvent> events = new List<CombatEvent>(64);

            for (int i = 0; i < 10; i++)
            {
                sim.AddUnit(CreateUnit(i + 1, TeamId.Player, AttackKind.Melee, new SimVector2(-1f, i * 0.5f), hp: 1000, dmg: 1, cooldown: 1));
                sim.AddUnit(CreateUnit(i + 101, TeamId.Enemy, AttackKind.Melee, new SimVector2(0f, i * 0.5f), hp: 1000, dmg: 1, cooldown: 1));
            }

            grid.Clear();
            for (int i = 0; i < 10; i++)
            {
                grid.Insert(i + 1, new SimVector2(-1f, i * 0.5f));
                grid.Insert(i + 101, new SimVector2(0f, i * 0.5f));
            }

            for (int t = 0; t < 5; t++) { sim.Tick(t, grid, match, events); }

#if UNITY_EDITOR
            Assert.That(() => sim.Tick(5, grid, match, events), Is.Not.AllocatingGCMemory());
#else
            _ = GC.GetAllocatedBytesForCurrentThread();
            long before = GC.GetAllocatedBytesForCurrentThread();
            sim.Tick(5, grid, match, events);
            long after = GC.GetAllocatedBytesForCurrentThread();
            Assert.That(after - before, NUnit.Framework.Is.EqualTo(0));
#endif
        }
    }
}
