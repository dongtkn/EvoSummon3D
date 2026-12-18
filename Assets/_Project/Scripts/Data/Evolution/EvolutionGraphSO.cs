using System;
using System.Collections.Generic;
using EvoSummon.Core.Stats;
using EvoSummon.Data.Cards;
using UnityEngine;

namespace EvoSummon.Data.Evolution
{
    /// <summary>
    /// Serializable rule defining a single T1 -> T2 -> T3 unit evolution transition,
    /// its stat bonuses, and its 3D presentation adjustments.
    /// </summary>
    [Serializable]
    public struct EvolutionRuleEntry
    {
        public UnitArchetype Archetype;
        public int FromTier;
        public ElementAffinity CatalystAffinity;
        public int ToTier;
        public int FlatHealth;
        public int FlatDamage;
        public float FlatMoveSpeed;
        public float HealthMultiplier;
        public float DamageMultiplier;
        public float MoveSpeedMultiplier;
        public Color TintColor;
        public float ScaleMultiplier;

        public StatModifier ToStatModifier()
        {
            return new StatModifier(
                FlatHealth,
                FlatDamage,
                FlatMoveSpeed,
                HealthMultiplier > 0f ? HealthMultiplier : 1f,
                DamageMultiplier > 0f ? DamageMultiplier : 1f,
                MoveSpeedMultiplier > 0f ? MoveSpeedMultiplier : 1f);
        }
    }

    /// <summary>
    /// Data asset storing all valid elemental evolution branches for the vertical slice.
    /// </summary>
    [CreateAssetMenu(fileName = "SO_EvoGraph_New", menuName = "EvoSummon/Data/Evolution Graph")]
    public sealed class EvolutionGraphSO : ScriptableObject
    {
        [SerializeField] private EvolutionRuleEntry[] _rules = null;

        public IReadOnlyList<EvolutionRuleEntry> Rules => _rules ?? Array.Empty<EvolutionRuleEntry>();
    }
}
