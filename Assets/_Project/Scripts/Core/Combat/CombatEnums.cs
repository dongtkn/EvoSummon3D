namespace EvoSummon.Core.Combat
{
    public enum TeamId
    {
        Player = 0,
        Enemy = 1
    }

    public enum AttackKind
    {
        Melee = 0,
        Projectile = 1,
        AreaOfEffect = 2
    }

    public enum CombatEventKind
    {
        MoveOrdered = 0,
        ProjectileFired = 1,
        UnitDamaged = 2,
        UnitDied = 3,
        NexusDamaged = 4
    }
}
