namespace EvoSummon.Core.Waves
{
    /// <summary>
    /// Immutable spawn instruction emitted by <see cref="EnemyWaveScheduler.Tick"/>.
    /// </summary>
    public readonly struct WaveSpawnRequest
    {
        public readonly int ArchetypeId;
        public readonly int LaneIndex;

        public WaveSpawnRequest(int archetypeId, int laneIndex)
        {
            ArchetypeId = archetypeId;
            LaneIndex = laneIndex;
        }
    }
}
