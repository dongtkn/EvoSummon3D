using EvoSummon.Core.Simulation;

namespace EvoSummon.Core.Combat
{
    /// <summary>
    /// Mutable simulation state for a single active unit in <see cref="CombatSimulation"/>.
    /// </summary>
    public struct CombatUnitState
    {
        public int UnitId;
        public TeamId Team;
        public AttackKind AttackKind;
        public SimVector2 Position;
        public int CurrentHp;
        public int MaxHp;
        public int AttackDamage;
        public float DetectionRadius;
        public float AttackRange;
        public float AoeRadius;
        public float ProjectileSpeed;
        public int AttackCooldownTicks;
        public int NextAttackTick;
        public int TargetUnitId;
        public bool IsAlive;

        public CombatUnitState(
            int unitId,
            TeamId team,
            AttackKind attackKind,
            SimVector2 position,
            int currentHp,
            int maxHp,
            int attackDamage,
            float detectionRadius,
            float attackRange,
            float aoeRadius,
            float projectileSpeed,
            int attackCooldownTicks,
            int nextAttackTick,
            int targetUnitId,
            bool isAlive)
        {
            UnitId = unitId;
            Team = team;
            AttackKind = attackKind;
            Position = position;
            CurrentHp = currentHp;
            MaxHp = maxHp;
            AttackDamage = attackDamage;
            DetectionRadius = detectionRadius;
            AttackRange = attackRange;
            AoeRadius = aoeRadius;
            ProjectileSpeed = projectileSpeed;
            AttackCooldownTicks = attackCooldownTicks;
            NextAttackTick = nextAttackTick;
            TargetUnitId = targetUnitId;
            IsAlive = isAlive;
        }
    }
}
