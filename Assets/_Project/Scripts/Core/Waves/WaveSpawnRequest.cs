namespace EvoSummon.Core.Waves
{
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
