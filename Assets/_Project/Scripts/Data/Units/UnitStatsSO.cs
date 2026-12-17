using EvoSummon.Data.Cards;
using UnityEngine;

namespace EvoSummon.Data.Units
{
    /// <summary>
    /// Immutable runtime configuration asset defining base combat and navigation
    /// parameters for a summonable or evolved unit archetype.
    /// </summary>
    [CreateAssetMenu(fileName = "SO_Unit_New", menuName = "EvoSummon/Data/Unit Stats")]
    public sealed class UnitStatsSO : ScriptableObject
    {
        [Header("Classification")]
        [SerializeField] private UnitArchetype _archetype = UnitArchetype.Vanguard;
        [SerializeField] private ElementAffinity _affinity = ElementAffinity.Neutral;

        [Header("Combat & Navigation")]
        [Min(1)]
        [SerializeField] private int _maxHealth = 100;
        [Min(0.1f)]
        [SerializeField] private float _moveSpeed = 3.5f;
        [Min(0.5f)]
        [SerializeField] private float _detectionRadius = 6f;
        [Min(0.1f)]
        [SerializeField] private float _attackRange = 1.5f;
        [Min(0.1f)]
        [SerializeField] private float _stoppingDistance = 1.25f;

        public UnitArchetype Archetype => _archetype;
        public ElementAffinity Affinity => _affinity;
        public int MaxHealth => _maxHealth;
        public float MoveSpeed => _moveSpeed;
        public float DetectionRadius => _detectionRadius;
        public float AttackRange => _attackRange;
        public float StoppingDistance => _stoppingDistance;
    }
}
