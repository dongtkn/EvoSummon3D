using System.Collections.Generic;

namespace EvoSummon.Core.Waves
{
    /// <summary>
    /// Deterministic cyclic enemy wave scheduler with 0 B steady-state heap allocations.
    /// </summary>
    public sealed class EnemyWaveScheduler
    {
        private readonly struct PatternEntry
        {
            public readonly int ArchetypeId;
            public readonly int LaneIndex;

            public PatternEntry(int archetypeId, int laneIndex)
            {
                ArchetypeId = archetypeId;
                LaneIndex = laneIndex;
            }
        }

        private readonly int _initialDelayTicks;
        private readonly int _spawnIntervalTicks;
        private readonly List<PatternEntry> _pattern;
        private int _nextSpawnTick;
        private int _patternCursor;

        public EnemyWaveScheduler(int initialDelayTicks = 30, int spawnIntervalTicks = 55, int initialCapacity = 16)
        {
            _initialDelayTicks = initialDelayTicks >= 0 ? initialDelayTicks : 0;
            _spawnIntervalTicks = spawnIntervalTicks > 0 ? spawnIntervalTicks : 1;
            _pattern = new List<PatternEntry>(initialCapacity > 0 ? initialCapacity : 16);
            Reset();
        }

        public void Clear()
        {
            _pattern.Clear();
            Reset();
        }

        public void AddEntry(int archetypeId, int laneIndex)
        {
            _pattern.Add(new PatternEntry(archetypeId, laneIndex));
        }

        public void Reset()
        {
            _nextSpawnTick = _initialDelayTicks;
            _patternCursor = 0;
        }

        public void Tick(int currentTick, List<WaveSpawnRequest> outSpawns)
        {
            outSpawns.Clear();
            if (_pattern.Count == 0 || currentTick < _nextSpawnTick)
            {
                return;
            }

            PatternEntry entry = _pattern[_patternCursor];
            outSpawns.Add(new WaveSpawnRequest(entry.ArchetypeId, entry.LaneIndex));

            _patternCursor++;
            if (_patternCursor >= _pattern.Count)
            {
                _patternCursor = 0;
            }

            _nextSpawnTick = currentTick + _spawnIntervalTicks;
        }
    }
}
