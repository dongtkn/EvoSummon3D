namespace EvoSummon.Core.Stats
{
    public readonly struct StatModifier
    {
        public readonly int FlatHealth;
        public readonly int FlatDamage;
        public readonly float FlatMoveSpeed;
        public readonly float HealthMultiplier;
        public readonly float DamageMultiplier;
        public readonly float MoveSpeedMultiplier;

        public static StatModifier Identity => new StatModifier(0, 0, 0f, 1f, 1f, 1f);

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

        public static float Apply(float baseValue, float flat, float multiplier)
        {
            float effectiveMultiplier = multiplier > 0f ? multiplier : 1f;
            float result = (baseValue + flat) * effectiveMultiplier;
            return result > 0f ? result : 0f;
        }
    }
}
