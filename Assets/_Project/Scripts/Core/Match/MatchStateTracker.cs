using System;

namespace EvoSummon.Core.Match
{
    /// <summary>
    /// Tracks player and enemy Nexus health pools and emits match-end transitions exactly once per match.
    /// </summary>
    public sealed class MatchStateTracker
    {
        /// <summary>
        /// Invoked once when either Nexus reaches 0 HP and the match transitions out of <see cref="MatchPhase.Playing"/>.
        /// </summary>
        public event Action<MatchPhase> OnMatchEnded;

        /// <summary>Gets the current lifecycle phase of the match.</summary>
        public MatchPhase Phase { get; private set; }

        /// <summary>Gets the current health of the player's Nexus.</summary>
        public int PlayerNexusHp { get; private set; }

        /// <summary>Gets the current health of the enemy's Nexus.</summary>
        public int EnemyNexusHp { get; private set; }

        /// <summary>Gets the starting/maximum health of the player's Nexus.</summary>
        public int MaxPlayerNexusHp { get; }

        /// <summary>Gets the starting/maximum health of the enemy's Nexus.</summary>
        public int MaxEnemyNexusHp { get; }

        /// <summary>
        /// Initializes a new <see cref="MatchStateTracker"/> with strictly positive Nexus health pools.
        /// </summary>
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

        /// <summary>
        /// Applies damage to the player's Nexus. Transitions to <see cref="MatchPhase.Defeat"/> on 0 HP.
        /// </summary>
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

        /// <summary>
        /// Applies damage to the enemy's Nexus. Transitions to <see cref="MatchPhase.Victory"/> on 0 HP.
        /// </summary>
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

        /// <summary>
        /// Restores both Nexus health pools to maximum and resets the phase to <see cref="MatchPhase.Playing"/>.
        /// </summary>
        public void Reset()
        {
            PlayerNexusHp = MaxPlayerNexusHp;
            EnemyNexusHp = MaxEnemyNexusHp;
            Phase = MatchPhase.Playing;
        }
    }
}
