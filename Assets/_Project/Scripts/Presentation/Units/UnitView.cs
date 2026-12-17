using System;
using EvoSummon.Core.Simulation;
using EvoSummon.Data.Units;
using UnityEngine;

namespace EvoSummon.Presentation.Units
{
    /// <summary>
    /// Pooled 3D unit presentation facade binding simulation unit identity and stats
    /// to <see cref="UnitNavSyncBehaviour"/> without per-spawn delegate allocations.
    /// </summary>
    [RequireComponent(typeof(UnitNavSyncBehaviour))]
    public sealed class UnitView : MonoBehaviour
    {
        private UnitNavSyncBehaviour _navSync;
        private Transform _transform;
        private Action<UnitView> _onDespawn;
        private UnitStatsSO _stats;
        private int _unitId;
        private bool _isActiveInArena;

        public int UnitId => _unitId;
        public UnitStatsSO Stats => _stats;
        public UnitNavSyncBehaviour NavSync => _navSync;
        public bool IsActiveInArena => _isActiveInArena;

        private void Awake()
        {
            _navSync = GetComponent<UnitNavSyncBehaviour>();
            _transform = transform;
        }

        private void OnDestroy()
        {
            _onDespawn = null;
            _stats = null;
            _isActiveInArena = false;
        }

        public void Initialize(Action<UnitView> onDespawn)
        {
            _onDespawn = onDespawn;
        }

        public void Bind(int unitId, SimVector2 spawnPos, UnitStatsSO stats = null)
        {
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            _unitId = unitId;
            _stats = stats;
            _isActiveInArena = true;

            if (_navSync != null)
            {
                _navSync.ApplyStats(stats);
                float yHeight = _transform != null ? _transform.position.y : 0f;
                _navSync.WarpTo(spawnPos, yHeight);
            }
        }

        public void Despawn()
        {
            if (!_isActiveInArena)
            {
                return;
            }

            _isActiveInArena = false;
            _stats = null;
            _unitId = 0;

            if (_onDespawn != null)
            {
                _onDespawn.Invoke(this);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }
}
