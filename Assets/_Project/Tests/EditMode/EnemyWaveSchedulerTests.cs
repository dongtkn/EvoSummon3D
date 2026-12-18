using System.Collections.Generic;
using EvoSummon.Core.Waves;
using NUnit.Framework;

namespace EvoSummon.Tests.EditMode
{
    public sealed class EnemyWaveSchedulerTests
    {
        [Test]
        public void Tick_RespectsInitialDelayAndInterval()
        {
            EnemyWaveScheduler scheduler = new EnemyWaveScheduler(initialDelayTicks: 10, spawnIntervalTicks: 5);
            scheduler.AddEntry(1, 0);
            List<WaveSpawnRequest> spawns = new List<WaveSpawnRequest>(4);

            scheduler.Tick(9, spawns);
            Assert.That(spawns.Count, Is.EqualTo(0));

            scheduler.Tick(10, spawns);
            Assert.That(spawns.Count, Is.EqualTo(1));
            Assert.That(spawns[0].ArchetypeId, Is.EqualTo(1));
            Assert.That(spawns[0].LaneIndex, Is.EqualTo(0));

            scheduler.Tick(14, spawns);
            Assert.That(spawns.Count, Is.EqualTo(0));

            scheduler.Tick(15, spawns);
            Assert.That(spawns.Count, Is.EqualTo(1));
        }

        [Test]
        public void Tick_CyclesThroughTwoLanePattern()
        {
            EnemyWaveScheduler scheduler = new EnemyWaveScheduler(initialDelayTicks: 0, spawnIntervalTicks: 10);
            scheduler.AddEntry(101, 0);
            scheduler.AddEntry(102, 1);
            List<WaveSpawnRequest> spawns = new List<WaveSpawnRequest>(4);

            scheduler.Tick(0, spawns);
            Assert.That(spawns[0].ArchetypeId, Is.EqualTo(101));
            Assert.That(spawns[0].LaneIndex, Is.EqualTo(0));

            scheduler.Tick(10, spawns);
            Assert.That(spawns[0].ArchetypeId, Is.EqualTo(102));
            Assert.That(spawns[0].LaneIndex, Is.EqualTo(1));

            scheduler.Tick(20, spawns);
            Assert.That(spawns[0].ArchetypeId, Is.EqualTo(101));
            Assert.That(spawns[0].LaneIndex, Is.EqualTo(0));
        }

        [Test]
        public void Reset_RestartsDelayAndPatternCursor()
        {
            EnemyWaveScheduler scheduler = new EnemyWaveScheduler(initialDelayTicks: 5, spawnIntervalTicks: 5);
            scheduler.AddEntry(1, 0);
            scheduler.AddEntry(2, 1);
            List<WaveSpawnRequest> spawns = new List<WaveSpawnRequest>(4);

            scheduler.Tick(5, spawns);
            Assert.That(spawns[0].ArchetypeId, Is.EqualTo(1));

            scheduler.Reset();
            scheduler.Tick(4, spawns);
            Assert.That(spawns.Count, Is.EqualTo(0));

            scheduler.Tick(5, spawns);
            Assert.That(spawns.Count, Is.EqualTo(1));
            Assert.That(spawns[0].ArchetypeId, Is.EqualTo(1));
        }

        [Test]
        public void Tick_WithEmptyPattern_EmitsNothing()
        {
            EnemyWaveScheduler scheduler = new EnemyWaveScheduler(initialDelayTicks: 0, spawnIntervalTicks: 1);
            List<WaveSpawnRequest> spawns = new List<WaveSpawnRequest>(4);

            scheduler.Tick(0, spawns);
            scheduler.Tick(1, spawns);
            Assert.That(spawns.Count, Is.EqualTo(0));
        }
    }
}
