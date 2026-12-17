using System;
using System.Collections.Generic;
using EvoSummon.Core.Commands;
using EvoSummon.Core.Simulation;
using EvoSummon.Data.Units;
using EvoSummon.Presentation.Pooling;
using EvoSummon.Presentation.Simulation;
using EvoSummon.Presentation.Units;
using UnityEngine;

namespace EvoSummon.Bootstrap
{
    /// <summary>
    /// Thin Scene Composition Root that instantiates core simulation services,
    /// manages pooled arena unit views, and syncs active unit positions into <see cref="SpatialHashGrid"/>.
    /// </summary>
    public sealed class ArenaBootstrapper : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private SimulationTickerBehaviour _simulationTicker = null;
        [SerializeField, Min(1)] private int _commandQueueInitialCapacity = 64;

        [Header("Spatial & Pooling")]
        [SerializeField, Min(0.25f)] private float _spatialCellSize = 2.5f;
        [SerializeField, Min(1)] private int _spatialInitialCapacity = 128;
        [SerializeField] private UnitView _unitViewPrefab = null;
        [SerializeField, Min(0)] private int _unitPoolPrewarmCount = 24;
        [SerializeField] private Transform _unitPoolRoot = null;

        private CommandQueue _commandQueue;
        private SpatialHashGrid _spatialGrid;
        private ObjectPool<UnitView> _unitPool;
        private List<UnitView> _activeUnits;
        private Action<UnitView> _despawnUnitDelegate;
        private int _nextUnitId = 1;

        public CommandQueue CommandQueue => _commandQueue;
        public SpatialHashGrid SpatialGrid => _spatialGrid;
        public int ActiveUnitCount => _activeUnits != null ? _activeUnits.Count : 0;

        private void Awake()
        {
            if (_simulationTicker == null)
            {
                Debug.LogError("[ArenaBootstrapper] Missing SimulationTickerBehaviour reference.", this);
                enabled = false;
                return;
            }

            _commandQueue = new CommandQueue(_commandQueueInitialCapacity > 0 ? _commandQueueInitialCapacity : 32);
            _simulationTicker.Initialize(_commandQueue);
            float cellSize = (_spatialCellSize > 0.01f && !float.IsInfinity(_spatialCellSize)) ? _spatialCellSize : 2.5f;
            int spatialCapacity = _spatialInitialCapacity > 0 ? _spatialInitialCapacity : 128;
            _spatialGrid = new SpatialHashGrid(cellSize, spatialCapacity);
            _activeUnits = new List<UnitView>(spatialCapacity > _unitPoolPrewarmCount ? spatialCapacity : _unitPoolPrewarmCount);
            _despawnUnitDelegate = DespawnUnit;
            _nextUnitId = 1;
            if (_unitViewPrefab != null)
            {
                _unitPool = new ObjectPool<UnitView>(CreateUnitViewInstance, OnUnitViewRented, OnUnitViewReturned, _unitPoolPrewarmCount);
                _unitPool.Prewarm(_unitPoolPrewarmCount);
            }
        }

        private void OnEnable() { if (_simulationTicker != null) _simulationTicker.OnTickAdvanced += HandleTickAdvanced; }

        private void OnDisable() { if (_simulationTicker != null) _simulationTicker.OnTickAdvanced -= HandleTickAdvanced; }

        private void OnDestroy()
        {
            _activeUnits?.Clear();
            _unitPool?.Clear();
            _spatialGrid?.Clear();
            _commandQueue?.Clear();
            _activeUnits = null;
            _unitPool = null;
            _spatialGrid = null;
            _commandQueue = null;
            _despawnUnitDelegate = null;
        }

        public UnitView SpawnUnit(UnitStatsSO stats, SimVector2 spawnPos)
        {
            if (_unitPool == null || _activeUnits == null)
            {
                Debug.LogError("[ArenaBootstrapper] Cannot spawn unit without an initialized UnitView pool.", this);
                return null;
            }

            UnitView unit = _unitPool.Rent();
            unit.Bind(_nextUnitId++, spawnPos, stats);
            _activeUnits.Add(unit);
            return unit;
        }

        public void DespawnUnit(UnitView unit)
        {
            if (unit == null) return;
            if (unit.IsActiveInArena)
            {
                unit.Despawn();
                return;
            }

            if (!RemoveActiveUnit(unit)) return;
            if (_unitPool != null) _unitPool.Return(unit);
            else unit.gameObject.SetActive(false);
        }

        public void ClearAllUnits()
        {
            if (_activeUnits == null) return;
            for (int i = _activeUnits.Count - 1; i >= 0; i--)
            {
                UnitView unit = _activeUnits[i];
                if (unit != null) unit.Despawn();
            }

            _activeUnits.Clear();
        }

        private void HandleTickAdvanced(int tick)
        {
            if (_spatialGrid == null || _activeUnits == null) return;

            _spatialGrid.Clear();
            int unitCount = _activeUnits.Count;
            for (int i = 0; i < unitCount; i++)
            {
                UnitView unit = _activeUnits[i];
                if (unit != null && unit.IsActiveInArena && unit.NavSync != null && unit.NavSync.TryReadPosition(out SimVector2 pos))
                {
                    _spatialGrid.Insert(unit.UnitId, pos);
                }
            }
        }

        private UnitView CreateUnitViewInstance()
        {
            UnitView instance = Instantiate(_unitViewPrefab, _unitPoolRoot);
            instance.Initialize(_despawnUnitDelegate);
            instance.gameObject.SetActive(false);
            return instance;
        }

        private void OnUnitViewRented(UnitView unit) { if (unit != null && !unit.gameObject.activeSelf) unit.gameObject.SetActive(true); }

        private void OnUnitViewReturned(UnitView unit) { if (unit != null && unit.gameObject.activeSelf) unit.gameObject.SetActive(false); }

        private bool RemoveActiveUnit(UnitView unit)
        {
            if (_activeUnits == null) return false;
            for (int i = _activeUnits.Count - 1; i >= 0; i--)
            {
                if (!ReferenceEquals(_activeUnits[i], unit)) continue;
                int lastIndex = _activeUnits.Count - 1;
                _activeUnits[i] = _activeUnits[lastIndex];
                _activeUnits.RemoveAt(lastIndex);
                return true;
            }

            return false;
        }
    }
}
