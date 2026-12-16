namespace EvoSummon.Data.Cards
{
    /// <summary>
    /// Classifies how a card behaves when played onto the 3D arena.
    /// </summary>
    public enum CardCategory
    {
        Summon = 0,
        EvolutionCatalyst = 1
    }

    /// <summary>
    /// Base Tier-1 combat archetypes available in the vertical slice.
    /// </summary>
    public enum UnitArchetype
    {
        Vanguard = 0,
        Ranger = 1,
        Arcanist = 2
    }

    /// <summary>
    /// Elemental branching affinity used for Tier-2 and Tier-3 unit evolutions.
    /// </summary>
    public enum ElementAffinity
    {
        Neutral = 0,
        Flame = 1,
        Frost = 2,
        Storm = 3
    }
}
