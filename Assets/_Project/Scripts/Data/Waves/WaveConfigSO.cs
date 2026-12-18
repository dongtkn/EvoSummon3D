using System;
using EvoSummon.Data.Cards;
using UnityEngine;

namespace EvoSummon.Data.Waves
{
    /// <summary>
    /// Immutable wave schedule configuration defining enemy spawn timing and lane assignments.
    /// </summary>
    [CreateAssetMenu(fileName = "SO_Wave_New", menuName = "EvoSummon/Data/Wave Config")]
    public sealed class WaveConfigSO : ScriptableObject
    {
        [Serializable]
        public struct WaveEntry
        {
            public UnitArchetype Archetype;
            [Range(0, 1)]
            public int LaneIndex;
        }

        [Min(0)]
        [SerializeField] private int _initialDelayTicks = 30;
        [Min(1)]
        [SerializeField] private int _spawnIntervalTicks = 55;
        [SerializeField] private WaveEntry[] _entries = null;

        public int InitialDelayTicks => _initialDelayTicks;
        public int SpawnIntervalTicks => _spawnIntervalTicks;
        public WaveEntry[] Entries => _entries;
    }
}
