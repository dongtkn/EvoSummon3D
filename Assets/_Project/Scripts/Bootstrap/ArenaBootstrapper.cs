using System;
using System.Collections.Generic;
using EvoSummon.Core.Commands;
using EvoSummon.Core.Simulation;
using EvoSummon.Data.Cards;
using EvoSummon.Data.Evolution;
using EvoSummon.Data.Units;
using EvoSummon.Presentation.Input;
using EvoSummon.Presentation.Pooling;
using EvoSummon.Presentation.Simulation;
using EvoSummon.Presentation.Units;
using EvoSummon.UI.HUD;
using UnityEngine;

namespace EvoSummon.Bootstrap
{
    /// <summary>
    /// Thin Scene Composition Root instantiating core simulation services, managing pooled arena unit views,
    /// syncing positions into <see cref="SpatialHashGrid"/>, and hosting <see cref="ArenaMatchCoordinator"/>.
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

        [Header("Match & Cards")]
        [SerializeField] private CardDefinitionSO[] _deckCards = null;
        [SerializeField] private EvolutionGraphSO _evolutionGraph = null;
        [SerializeField] private ArenaCardInputBehaviour _cardInput = null;
        [SerializeField] private HandHudBehaviour _handHud = null;
        [SerializeField] private EssenceHudBehaviour _essenceHud = null;
        [SerializeField] private MatchResultHudBehaviour _matchResultHud = null;
        [SerializeField, Min(1)] private int _startingEssence = 4;
        [SerializeField, Min(1)] private int _maxEssence = 10;
        [SerializeField, Min(0.001f)] private float _essenceRegenPerTick = 0.05f;
        [SerializeField, Min(1)] private int _initialNexusHp = 1000;

        private CommandQueue _commandQueue;
        private SpatialHashGrid _spatialGrid;
        private ObjectPool<UnitView> _unitPool;
        private List<UnitView> _activeUnits;
        private Action<UnitView> _despawnUnitDelegate;
        private Action<int> _tickAdvancedDelegate;
        private ArenaMatchCoordinator _matchCoordinator;
        private Action<int, Vector2> _cardDroppedDelegate;
        private Action _restartClickedDelegate;
        private int _nextUnitId = 1;

        public CommandQueue CommandQueue => _commandQueue;
        public SpatialHashGrid SpatialGrid => _spatialGrid;
        public ArenaMatchCoordinator MatchCoordinator => _matchCoordinator;
        public int ActiveUnitCount => _activeUnits != null ? _activeUnits.Count : 0;

        private void Awake()
        {
            if (_simulationTicker == null) { Debug.LogError("[ArenaBootstrapper] Missing SimulationTickerBehaviour.", this); enabled = false; return; }
            _commandQueue = new CommandQueue(_commandQueueInitialCapacity > 0 ? _commandQueueInitialCapacity : 32);
            _simulationTicker.Initialize(_commandQueue);
            float cellSize = (_spatialCellSize > 0.01f && !float.IsInfinity(_spatialCellSize)) ? _spatialCellSize : 2.5f;
            int spatialCap = _spatialInitialCapacity > 0 ? _spatialInitialCapacity : 128;
            _spatialGrid = new SpatialHashGrid(cellSize, spatialCap);
            _activeUnits = new List<UnitView>(spatialCap > _unitPoolPrewarmCount ? spatialCap : _unitPoolPrewarmCount);
            _despawnUnitDelegate = DespawnUnit;
            _tickAdvancedDelegate = HandleTickAdvanced;
            _nextUnitId = 1;
            if (_unitViewPrefab != null) { _unitPool = new ObjectPool<UnitView>(CreateUnitViewInstance, OnUnitViewRented, OnUnitViewReturned, _unitPoolPrewarmCount); _unitPool.Prewarm(_unitPoolPrewarmCount); }
            if (_deckCards != null && _deckCards.Length > 0)
            {
                _matchCoordinator = new ArenaMatchCoordinator(
                    _commandQueue, _simulationTicker, this, _cardInput, _handHud, _essenceHud, _matchResultHud,
                    _deckCards, _evolutionGraph, _startingEssence, _maxEssence, _essenceRegenPerTick, _initialNexusHp);
                _cardDroppedDelegate = HandleHudCardDropped;
                _restartClickedDelegate = HandleHudRestartClicked;
            }
        }

        private void OnEnable()
        {
            if (_simulationTicker != null && _tickAdvancedDelegate != null) _simulationTicker.OnTickAdvanced += _tickAdvancedDelegate;
            if (_matchCoordinator == null) return;
            if (_handHud != null) _handHud.OnCardDropped += _cardDroppedDelegate;
            if (_matchResultHud != null) _matchResultHud.OnRestartClicked += _restartClickedDelegate;
        }

        private void OnDisable()
        {
            if (_simulationTicker != null && _tickAdvancedDelegate != null) _simulationTicker.OnTickAdvanced -= _tickAdvancedDelegate;
            if (_matchCoordinator == null) return;
            if (_handHud != null) _handHud.OnCardDropped -= _cardDroppedDelegate;
            if (_matchResultHud != null) _matchResultHud.OnRestartClicked -= _restartClickedDelegate;
        }

        private void OnDestroy()
        {
            _matchCoordinator?.Dispose(); _matchCoordinator = null;
            _cardDroppedDelegate = null; _restartClickedDelegate = null; _tickAdvancedDelegate = null;
            _activeUnits?.Clear(); _unitPool?.Clear(); _spatialGrid?.Clear(); _commandQueue?.Clear();
            _activeUnits = null; _unitPool = null; _spatialGrid = null; _commandQueue = null; _despawnUnitDelegate = null;
        }

        public UnitView SpawnUnit(UnitStatsSO stats, SimVector2 spawnPos)
        {
            if (_unitPool == null || _activeUnits == null) { Debug.LogError("[ArenaBootstrapper] Pool not initialized.", this); return null; }
            UnitView unit = _unitPool.Rent();
            unit.Bind(_nextUnitId++, spawnPos, stats);
            _activeUnits.Add(unit);
            return unit;
        }

        public void DespawnUnit(UnitView unit)
        {
            if (unit == null) return;
            if (unit.IsActiveInArena) { unit.Despawn(); return; }
            if (!RemoveActiveUnit(unit)) return;
            if (_unitPool != null) _unitPool.Return(unit);
            else unit.gameObject.SetActive(false);
        }

        public void ClearAllUnits()
        {
            if (_activeUnits == null) return;
            for (int i = _activeUnits.Count - 1; i >= 0; i--) if (_activeUnits[i] != null) _activeUnits[i].Despawn();
            _activeUnits.Clear();
        }

        public bool TryGetActiveUnit(int unitId, out UnitView unit)
        {
            if (_activeUnits != null && unitId > 0)
            {
                for (int i = 0; i < _activeUnits.Count; i++)
                {
                    UnitView candidate = _activeUnits[i];
                    if (candidate != null && candidate.IsActiveInArena && candidate.UnitId == unitId) { unit = candidate; return true; }
                }
            }
            unit = null;
            return false;
        }

        private void HandleTickAdvanced(int tick)
        {
            if (_spatialGrid != null && _activeUnits != null)
            {
                _spatialGrid.Clear();
                for (int i = 0; i < _activeUnits.Count; i++)
                {
                    UnitView u = _activeUnits[i];
                    if (u != null && u.IsActiveInArena && u.NavSync != null && u.NavSync.TryReadPosition(out SimVector2 p))
                        _spatialGrid.Insert(u.UnitId, p);
                }
            }
            _matchCoordinator?.Tick(tick);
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
        private void HandleHudCardDropped(int slotIndex, Vector2 screenPos) => _matchCoordinator?.HandleCardDropped(slotIndex, screenPos);
        private void HandleHudRestartClicked() => _matchCoordinator?.RestartMatch();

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
