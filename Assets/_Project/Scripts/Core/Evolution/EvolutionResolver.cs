using System;
using System.Collections.Generic;
using EvoSummon.Core.Stats;

namespace EvoSummon.Core.Evolution
{
    public sealed class EvolutionResolver
    {
        public const int MinTier = 1;
        public const int MaxTier = 3;

        private readonly struct Rule
        {
            public readonly int ArchetypeId;
            public readonly int FromTier;
            public readonly int CatalystId;
            public readonly int ToTier;
            public readonly StatModifier Bonus;

            public Rule(int archetypeId, int fromTier, int catalystId, int toTier, StatModifier bonus)
            {
                ArchetypeId = archetypeId;
                FromTier = fromTier;
                CatalystId = catalystId;
                ToTier = toTier;
                Bonus = bonus;
            }
        }

        private readonly List<Rule> _rules;

        public EvolutionResolver(int initialCapacity = 32)
        {
            int capacity = initialCapacity > 0 ? initialCapacity : 32;
            _rules = new List<Rule>(capacity);
        }

        public void Clear()
        {
            _rules.Clear();
        }

        public void RegisterRule(int archetypeId, int fromTier, int catalystId, int toTier, StatModifier bonus)
        {
            if (fromTier < MinTier || fromTier >= MaxTier)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(fromTier),
                    "Source tier must be within [MinTier, MaxTier - 1].");
            }

            if (toTier <= fromTier || toTier > MaxTier)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(toTier),
                    "Target tier must be strictly greater than fromTier and at most MaxTier.");
            }

            for (int i = 0; i < _rules.Count; i++)
            {
                Rule existing = _rules[i];
                if (existing.ArchetypeId == archetypeId
                    && existing.FromTier == fromTier
                    && existing.CatalystId == catalystId)
                {
                    _rules[i] = new Rule(archetypeId, fromTier, catalystId, toTier, bonus);
                    return;
                }
            }

            _rules.Add(new Rule(archetypeId, fromTier, catalystId, toTier, bonus));
        }

        public bool TryResolve(
            int archetypeId,
            int currentTier,
            int catalystId,
            out int nextTier,
            out StatModifier bonus)
        {
            if (currentTier < MinTier || currentTier >= MaxTier)
            {
                nextTier = currentTier;
                bonus = StatModifier.Identity;
                return false;
            }

            for (int i = 0; i < _rules.Count; i++)
            {
                Rule rule = _rules[i];
                if (rule.ArchetypeId == archetypeId
                    && rule.FromTier == currentTier
                    && rule.CatalystId == catalystId)
                {
                    nextTier = rule.ToTier;
                    bonus = rule.Bonus;
                    return true;
                }
            }

            nextTier = currentTier;
            bonus = StatModifier.Identity;
            return false;
        }
    }
}
