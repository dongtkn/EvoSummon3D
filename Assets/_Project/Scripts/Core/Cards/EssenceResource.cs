using System;

namespace EvoSummon.Core.Cards
{
    public sealed class EssenceResource
    {
        private readonly int _startingEssence;
        private readonly float _regenPerTick;
        private float _accumulator;

        public int Current { get; private set; }

        public int Max { get; }

        public float Normalized => Max > 0 ? (float)Current / Max : 0f;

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

        public bool CanSpend(int cost)
        {
            return cost >= 0 && Current >= cost;
        }

        public bool TrySpend(int cost)
        {
            if (!CanSpend(cost))
            {
                return false;
            }

            Current -= cost;
            return true;
        }

        public void Reset()
        {
            Current = _startingEssence;
            _accumulator = 0f;
        }
    }
}
