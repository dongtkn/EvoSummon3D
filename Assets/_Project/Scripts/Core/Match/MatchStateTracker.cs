using System;

namespace EvoSummon.Core.Match
{
    public sealed class MatchStateTracker
    {
        public event Action<MatchPhase> OnMatchEnded;

        public MatchPhase Phase { get; private set; }

        public int PlayerNexusHp { get; private set; }

        public int EnemyNexusHp { get; private set; }

        public int MaxPlayerNexusHp { get; }

        public int MaxEnemyNexusHp { get; }

        public MatchStateTracker(int initialPlayerNexusHp = 1000, int initialEnemyNexusHp = 1000)
        {
            if (initialPlayerNexusHp <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(initialPlayerNexusHp),
                    "Initial player Nexus HP must be greater than zero.");
            }

            if (initialEnemyNexusHp <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(initialEnemyNexusHp),
                    "Initial enemy Nexus HP must be greater than zero.");
            }

            MaxPlayerNexusHp = initialPlayerNexusHp;
            MaxEnemyNexusHp = initialEnemyNexusHp;
            Reset();
        }

        public void DamagePlayerNexus(int amount)
        {
            if (amount <= 0 || Phase != MatchPhase.Playing)
            {
                return;
            }

            PlayerNexusHp = amount >= PlayerNexusHp ? 0 : PlayerNexusHp - amount;
            if (PlayerNexusHp == 0)
            {
                Phase = MatchPhase.Defeat;
                OnMatchEnded?.Invoke(MatchPhase.Defeat);
            }
        }

        public void DamageEnemyNexus(int amount)
        {
            if (amount <= 0 || Phase != MatchPhase.Playing)
            {
                return;
            }

            EnemyNexusHp = amount >= EnemyNexusHp ? 0 : EnemyNexusHp - amount;
            if (EnemyNexusHp == 0)
            {
                Phase = MatchPhase.Victory;
                OnMatchEnded?.Invoke(MatchPhase.Victory);
            }
        }

        public void Reset()
        {
            PlayerNexusHp = MaxPlayerNexusHp;
            EnemyNexusHp = MaxEnemyNexusHp;
            Phase = MatchPhase.Playing;
        }
    }
}
