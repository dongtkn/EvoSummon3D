using System;

namespace EvoSummon.Core.Cards
{
    /// <summary>
    /// Deterministic tick-driven resource pool for card summoning and evolution catalysts.
    /// Allocates 0 B on the heap across all steady-state operations.
    /// </summary>
    public sealed class EssenceResource
    {
        private readonly int _startingEssence;
        private readonly float _regenPerTick;
        private float _accumulator;

        /// <summary>Gets the current integer Essence available to spend.</summary>
        public int Current { get; private set; }

        /// <summary>Gets the maximum Essence capacity.</summary>
        public int Max { get; }

        /// <summary>Gets the normalized fill ratio in [0, 1].</summary>
        public float Normalized => Max > 0 ? (float)Current / Max : 0f;

        /// <summary>
        /// Initializes a new <see cref="EssenceResource"/> with validated capacity and regeneration rate.
        /// </summary>
        public EssenceResource(int maxEssence = 10, int startingEssence = 4, float regenPerTick = 0.05f)
        {
            if (maxEssence <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxEssence),
                    "Maximum essence must be greater than zero.");
            }

            if (regenPerTick < 0f || float.IsNaN(regenPerTick) || float.IsInfinity(regenPerTick))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(regenPerTick),
                    "Regen per tick must be finite and non-negative.");
            }

            Max = maxEssence;
            _startingEssence = startingEssence < 0
                ? 0
                : (startingEssence > maxEssence ? maxEssence : startingEssence);
            _regenPerTick = regenPerTick;
            Reset();
        }

        /// <summary>
        /// Advances fractional regeneration by one simulation tick.
        /// Returns <c>true</c> only when integer <see cref="Current"/> increases.
        /// </summary>
        public bool Tick()
        {
            if (Current >= Max)
            {
                _accumulator = 0f;
                return false;
            }

            if (_regenPerTick <= 0f)
            {
                return false;
            }

            _accumulator += _regenPerTick;
            if (_accumulator < 1f)
            {
                return false;
            }

            int gained = (int)_accumulator;
            _accumulator -= gained;

            int previous = Current;
            int next = previous + gained;
            if (next >= Max)
            {
                Current = Max;
                _accumulator = 0f;
            }
            else
            {
                Current = next;
            }

            return Current > previous;
        }

        /// <summary>Returns <c>true</c> when <paramref name="cost"/> is non-negative and affordable.</summary>
        public bool CanSpend(int cost)
        {
            return cost >= 0 && Current >= cost;
        }

        /// <summary>Attempts to deduct <paramref name="cost"/> from <see cref="Current"/>.</summary>
        public bool TrySpend(int cost)
        {
            if (!CanSpend(cost))
            {
                return false;
            }

            Current -= cost;
            return true;
        }

        /// <summary>Restores <see cref="Current"/> to the clamped starting amount and clears the fractional accumulator.</summary>
        public void Reset()
        {
            Current = _startingEssence;
            _accumulator = 0f;
        }
    }
}
