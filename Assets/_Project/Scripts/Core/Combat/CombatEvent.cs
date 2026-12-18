using EvoSummon.Core.Simulation;

namespace EvoSummon.Core.Combat
{
    /// <summary>
    /// Immutable value-type combat event emitted by <see cref="CombatSimulation.Tick"/>.
    /// </summary>
    public readonly struct CombatEvent
    {
        public readonly CombatEventKind Kind;
        public readonly int SourceUnitId;
        public readonly int TargetUnitId;
        public readonly TeamId Team;
        public readonly SimVector2 StartPos;
        public readonly SimVector2 TargetPos;
        public readonly int Amount;
        public readonly float ProjectileSpeed;

        public CombatEvent(
            CombatEventKind kind,
            int sourceUnitId,
            int targetUnitId,
            TeamId team,
            SimVector2 startPos,
            SimVector2 targetPos,
            int amount,
            float projectileSpeed)
        {
            Kind = kind;
            SourceUnitId = sourceUnitId;
            TargetUnitId = targetUnitId;
            Team = team;
            StartPos = startPos;
            TargetPos = targetPos;
            Amount = amount;
            ProjectileSpeed = projectileSpeed;
        }
    }
}
