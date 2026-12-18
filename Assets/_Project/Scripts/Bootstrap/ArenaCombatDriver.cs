using System;
using System.Collections.Generic;
using EvoSummon.Core.Combat;
using EvoSummon.Core.Match;
using EvoSummon.Core.Simulation;
using EvoSummon.Core.Stats;
using EvoSummon.Core.Waves;
using EvoSummon.Data.Cards;
using EvoSummon.Data.Units;
using EvoSummon.Data.Waves;
using EvoSummon.Presentation.Arena;
using EvoSummon.Presentation.Combat;
using EvoSummon.Presentation.Pooling;
using EvoSummon.Presentation.Units;
using EvoSummon.UI.HUD;
using UnityEngine;

namespace EvoSummon.Bootstrap
{
    /// <summary>
    /// Bridges Core CombatSimulation and EnemyWaveScheduler with Presentation views and UI HUDs (0 B steady-state GC).
    /// </summary>
    public sealed class ArenaCombatDriver : IDisposable
    {
        private readonly ArenaBootstrapper _bootstrapper;
        private readonly MatchStateTracker _matchState;
        private readonly NexusHudBehaviour _nexusHud;
        private readonly StressTestHudBehaviour _stressHud;
        private readonly NexusView _playerNexus;
        private readonly NexusView _enemyNexus;
        private readonly ProjectileView _projectilePrefab;
        private readonly Transform _projectilePoolRoot;
        private readonly UnitStatsSO[] _waveUnitStats;
        private readonly CombatSimulation _combatSim;
        private readonly EnemyWaveScheduler _waveScheduler;
        private readonly ObjectPool<ProjectileView> _projectilePool;
        private readonly List<CombatEvent> _combatEvents = new List<CombatEvent>(128);
        private readonly List<WaveSpawnRequest> _waveRequests = new List<WaveSpawnRequest>(16);
        private readonly Action<ProjectileView> _returnProjectileDelegate;
        private bool _disposed;

        public ArenaCombatDriver(
            ArenaBootstrapper bootstrapper, MatchStateTracker matchState,
            NexusHudBehaviour nexusHud, StressTestHudBehaviour stressHud,
            NexusView playerNexus, NexusView enemyNexus,
            ProjectileView projectilePrefab, Transform projectilePoolRoot,
            WaveConfigSO waveConfig, UnitStatsSO[] waveUnitStats)
        {
            _bootstrapper = bootstrapper ?? throw new ArgumentNullException(nameof(bootstrapper));
            _matchState = matchState ?? throw new ArgumentNullException(nameof(matchState));
            _nexusHud = nexusHud; _stressHud = stressHud;
            _playerNexus = playerNexus; _enemyNexus = enemyNexus;
            _projectilePrefab = projectilePrefab; _projectilePoolRoot = projectilePoolRoot;
            _waveUnitStats = waveUnitStats;
            _combatSim = new CombatSimulation(-10.5f, 10.5f, 1.8f, 128);
            _waveScheduler = BuildWaveScheduler(waveConfig);
            _returnProjectileDelegate = ReturnProjectile;
            if (_projectilePrefab != null)
            {
                _projectilePool = new ObjectPool<ProjectileView>(CreateProjectileInstance, null, OnProjectileReturned, 48);
                _projectilePool.Prewarm(48);
            }
            RefreshNexusHud();
            _stressHud?.SetActiveUnitCount(0);
        }

        public void RegisterSpawnedUnit(UnitView unit, UnitStatsSO stats, TeamId team, SimVector2 pos)
        {
            if (_disposed || unit == null || stats == null) return;
            CombatUnitState state = new CombatUnitState(
                unit.UnitId, team, stats.AttackKind, pos, stats.MaxHealth, stats.MaxHealth,
                stats.AttackDamage, stats.DetectionRadius, stats.AttackRange, stats.AoeRadius,
                stats.ProjectileSpeed, stats.AttackCooldownTicks, 0, -1, true);
            _combatSim.AddUnit(in state);
        }

        public void NotifyUnitEvolved(int unitId, StatModifier bonus) => _combatSim.ApplyEvolution(unitId, bonus);

        public void Tick(int processedTick, SpatialHashGrid grid)
        {
            if (_disposed || _matchState.Phase != MatchPhase.Playing) return;
            IReadOnlyList<UnitView> active = _bootstrapper.ActiveUnits;
            for (int i = 0; i < active.Count; i++)
            {
                UnitView u = active[i];
                if (u != null && u.IsActiveInArena && u.NavSync != null && u.NavSync.TryReadPosition(out SimVector2 pos))
                    _combatSim.UpdatePosition(u.UnitId, pos);
            }
            _combatSim.Tick(processedTick, grid, _matchState, _combatEvents);
            ProcessCombatEvents();
            _waveScheduler.Tick(processedTick, _waveRequests);
            for (int i = 0; i < _waveRequests.Count; i++)
            {
                WaveSpawnRequest req = _waveRequests[i];
                UnitStatsSO stats = FindStatsByArchetype((UnitArchetype)req.ArchetypeId);
                if (stats != null)
                {
                    float z = req.LaneIndex == 0 ? -3.5f : 3.5f;
                    _bootstrapper.SpawnUnit(stats, new SimVector2(9.0f, z), TeamId.Enemy);
                }
            }
            _stressHud?.SetActiveUnitCount(_bootstrapper.ActiveUnitCount);
        }

        public void SpawnStressTest(int totalCount)
        {
            if (_disposed || totalCount <= 0 || _waveUnitStats == null || _waveUnitStats.Length == 0) return;
            int half = totalCount / 2;
            for (int i = 0; i < totalCount; i++)
            {
                bool isPlayer = i < half;
                int idx = isPlayer ? i : i - half;
                float x = isPlayer ? (-7f + (idx % 5)) : (3f + (idx % 5));
                float z = (idx % 2 == 0) ? -3.5f : 3.5f;
                UnitStatsSO stats = _waveUnitStats[idx % _waveUnitStats.Length];
                if (stats != null) _bootstrapper.SpawnUnit(stats, new SimVector2(x, z), isPlayer ? TeamId.Player : TeamId.Enemy);
            }
            _stressHud?.SetActiveUnitCount(_bootstrapper.ActiveUnitCount);
        }

        public void Reset()
        {
            _combatSim.Clear(); _waveScheduler.Reset();
            _playerNexus?.ResetVisual(); _enemyNexus?.ResetVisual();
            RefreshNexusHud(); _stressHud?.SetActiveUnitCount(0);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _combatEvents.Clear(); _waveRequests.Clear();
            _combatSim.Clear(); _projectilePool?.Clear();
        }

        private void ProcessCombatEvents()
        {
            for (int i = 0; i < _combatEvents.Count; i++)
            {
                CombatEvent evt = _combatEvents[i];
                switch (evt.Kind)
                {
                    case CombatEventKind.MoveOrdered:
                        if (_bootstrapper.TryGetActiveUnit(evt.SourceUnitId, out UnitView mover) && mover.NavSync != null)
                            mover.NavSync.ApplyDestination(evt.TargetPos);
                        break;
                    case CombatEventKind.ProjectileFired:
                        LaunchProjectile(evt);
                        break;
                    case CombatEventKind.UnitDied:
                        if (_bootstrapper.TryGetActiveUnit(evt.TargetUnitId, out UnitView dead)) dead.Despawn();
                        break;
                    case CombatEventKind.NexusDamaged:
                        if (evt.Team == TeamId.Player) _playerNexus?.TriggerHitFlash();
                        else _enemyNexus?.TriggerHitFlash();
                        RefreshNexusHud();
                        break;
                }
            }
        }

        private void LaunchProjectile(CombatEvent evt)
        {
            if (_projectilePool == null) return;
            ProjectileView proj = _projectilePool.Rent();
            Color tint = evt.Team == TeamId.Enemy ? new Color(1f, 0.35f, 0.35f, 1f) : new Color(0.35f, 0.75f, 1f, 1f);
            proj.Launch(new Vector3(evt.StartPos.X, 0.8f, evt.StartPos.Z), new Vector3(evt.TargetPos.X, 0.8f, evt.TargetPos.Z), evt.ProjectileSpeed, tint);
        }

        private void RefreshNexusHud() => _nexusHud?.SetNexusHealth(_matchState.PlayerNexusHp, _matchState.MaxPlayerNexusHp, _matchState.EnemyNexusHp, _matchState.MaxEnemyNexusHp);

        private UnitStatsSO FindStatsByArchetype(UnitArchetype archetype)
        {
            if (_waveUnitStats == null) return null;
            for (int i = 0; i < _waveUnitStats.Length; i++)
                if (_waveUnitStats[i] != null && _waveUnitStats[i].Archetype == archetype) return _waveUnitStats[i];
            return _waveUnitStats.Length > 0 ? _waveUnitStats[0] : null;
        }

        private static EnemyWaveScheduler BuildWaveScheduler(WaveConfigSO config)
        {
            if (config == null || config.Entries == null || config.Entries.Length == 0)
                return new EnemyWaveScheduler(30, 55, 16);
            EnemyWaveScheduler scheduler = new EnemyWaveScheduler(config.InitialDelayTicks, config.SpawnIntervalTicks, config.Entries.Length);
            for (int i = 0; i < config.Entries.Length; i++)
                scheduler.AddEntry((int)config.Entries[i].Archetype, config.Entries[i].LaneIndex);
            return scheduler;
        }

        private ProjectileView CreateProjectileInstance()
        {
            ProjectileView instance = UnityEngine.Object.Instantiate(_projectilePrefab, _projectilePoolRoot);
            instance.Initialize(_returnProjectileDelegate);
            instance.gameObject.SetActive(false);
            return instance;
        }

        private void ReturnProjectile(ProjectileView proj) => _projectilePool?.Return(proj);
        private static void OnProjectileReturned(ProjectileView proj) { if (proj != null && proj.gameObject.activeSelf) proj.gameObject.SetActive(false); }
    }
}
