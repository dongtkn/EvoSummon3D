namespace EvoSummon.Core.Stats
{
    /// <summary>
    /// Immutable value-type bundle of flat and multiplicative unit stat bonuses.
    /// </summary>
    public readonly struct StatModifier
    {
        public readonly int FlatHealth;
        public readonly int FlatDamage;
        public readonly float FlatMoveSpeed;
        public readonly float HealthMultiplier;
        public readonly float DamageMultiplier;
        public readonly float MoveSpeedMultiplier;

        /// <summary>
        /// Gets a neutral modifier that applies zero flat delta and 1x multipliers.
        /// </summary>
        public static StatModifier Identity => new StatModifier(0, 0, 0f, 1f, 1f, 1f);

        /// <summary>
        /// Initializes a new <see cref="StatModifier"/> with explicit flat and multiplicative adjustments.
        /// </summary>
        public StatModifier(
            int flatHealth,
            int flatDamage,
            float flatMoveSpeed,
            float healthMultiplier,
            float damageMultiplier,
            float moveSpeedMultiplier)
        {
            FlatHealth = flatHealth;
            FlatDamage = flatDamage;
            FlatMoveSpeed = flatMoveSpeed;
            HealthMultiplier = healthMultiplier;
            DamageMultiplier = damageMultiplier;
            MoveSpeedMultiplier = moveSpeedMultiplier;
        }

        /// <summary>
        /// Applies a flat offset and multiplier to <paramref name="baseValue"/>,
        /// treating non-positive multipliers as 1x and clamping the result to at least 0.
        /// </summary>
        public static float Apply(float baseValue, float flat, float multiplier)
        {
            float effectiveMultiplier = multiplier > 0f ? multiplier : 1f;
            float result = (baseValue + flat) * effectiveMultiplier;
            return result > 0f ? result : 0f;
        }
    }
}
