using System;
using EvoSummon.Core.Combat;
using EvoSummon.Core.Simulation;
using EvoSummon.Core.Stats;
using EvoSummon.Data.Units;
using UnityEngine;

namespace EvoSummon.Presentation.Units
{
    /// <summary>
    /// Pooled 3D unit presentation facade binding simulation unit identity, evolution visuals,
    /// and stats to <see cref="UnitNavSyncBehaviour"/> without per-spawn heap allocations.
    /// </summary>
    [RequireComponent(typeof(UnitNavSyncBehaviour))]
    public sealed class UnitView : MonoBehaviour
    {
        private UnitNavSyncBehaviour _navSync;
        private Transform _transform;
        private Renderer _renderer;
        private MaterialPropertyBlock _propertyBlock;
        private Vector3 _baseScale;
        private int _baseColorShaderId;
        private Action<UnitView> _onDespawn;
        private UnitStatsSO _stats;
        private int _unitId;
        private int _currentTier = 1;
        private TeamId _team = TeamId.Player;
        private bool _isActiveInArena;

        public int UnitId => _unitId;
        public int CurrentTier => _currentTier;
        public TeamId Team => _team;
        public UnitStatsSO Stats => _stats;
        public UnitNavSyncBehaviour NavSync => _navSync;
        public bool IsActiveInArena => _isActiveInArena;

        private void Awake()
        {
            _navSync = GetComponent<UnitNavSyncBehaviour>();
            _transform = transform;
            _renderer = GetComponentInChildren<Renderer>();
            _propertyBlock = new MaterialPropertyBlock();
            _baseScale = _transform != null ? _transform.localScale : Vector3.one;
            _baseColorShaderId = Shader.PropertyToID("_BaseColor");
        }

        private void OnDestroy()
        {
            _onDespawn = null;
            _stats = null;
            _renderer = null;
            _propertyBlock = null;
            _isActiveInArena = false;
        }

        public void Initialize(Action<UnitView> onDespawn)
        {
            _onDespawn = onDespawn;
        }

        public void Bind(int unitId, SimVector2 spawnPos, UnitStatsSO stats = null, TeamId team = TeamId.Player)
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            _unitId = unitId;
            _stats = stats;
            _currentTier = 1;
            _team = team;
            _isActiveInArena = true;

            if (_transform != null) _transform.localScale = _baseScale;
            if (_renderer != null && _propertyBlock != null)
            {
                Color teamColor = team == TeamId.Enemy
                    ? new Color(0.92f, 0.25f, 0.25f, 1f)
                    : new Color(0.25f, 0.55f, 0.95f, 1f);
                _propertyBlock.SetColor(_baseColorShaderId, teamColor);
                _renderer.SetPropertyBlock(_propertyBlock);
            }

            if (_navSync != null)
            {
                _navSync.ApplyStats(stats);
                float yHeight = _transform != null ? _transform.position.y : 0f;
                _navSync.WarpTo(spawnPos, yHeight);
            }
        }

        public void ApplyEvolutionVisual(
            int newTier,
            Color tint,
            float scaleMultiplier,
            UnitStatsSO baseStats,
            StatModifier bonus)
        {
            if (newTier > 0) _currentTier = newTier;
            if (_transform != null)
            {
                float safeScale = (scaleMultiplier > 0f && !float.IsInfinity(scaleMultiplier)) ? scaleMultiplier : 1f;
                _transform.localScale = _baseScale * safeScale;
            }

            if (_renderer != null && _propertyBlock != null)
            {
                _propertyBlock.SetColor(_baseColorShaderId, tint);
                _renderer.SetPropertyBlock(_propertyBlock);
            }

            UnitStatsSO effectiveStats = baseStats != null ? baseStats : _stats;
            if (_navSync != null && effectiveStats != null)
            {
                float evolvedMoveSpeed = StatModifier.Apply(
                    effectiveStats.MoveSpeed,
                    bonus.FlatMoveSpeed,
                    bonus.MoveSpeedMultiplier);
                if (evolvedMoveSpeed > 0f) _navSync.ApplyMoveSpeed(evolvedMoveSpeed);
            }
        }

        public void Despawn()
        {
            if (!_isActiveInArena) return;
            _isActiveInArena = false;
            _stats = null;
            _unitId = 0;
            _currentTier = 1;

            if (_onDespawn != null) _onDespawn.Invoke(this);
            else gameObject.SetActive(false);
        }
    }
}
