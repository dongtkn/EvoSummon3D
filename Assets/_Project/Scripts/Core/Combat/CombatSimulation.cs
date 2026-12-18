using System;
using System.Collections.Generic;
using EvoSummon.Core.Match;
using EvoSummon.Core.Simulation;
using EvoSummon.Core.Stats;

namespace EvoSummon.Core.Combat
{
    /// <summary>
    /// Pure C# deterministic combat simulation with O(1) swap-remove and 0 B steady-state GC.
    /// </summary>
    public sealed class CombatSimulation
    {
        private readonly float _playerNexusX;
        private readonly float _enemyNexusX;
        private readonly float _nexusAttackRangeSqr;
        private readonly List<CombatUnitState> _units;
        private readonly Dictionary<int, int> _idToIndex;
        private readonly List<int> _queryBuffer;
        private readonly List<int> _aoeBuffer;

        public int UnitCount => _units.Count;

        public CombatSimulation(float playerNexusX = -10.5f, float enemyNexusX = 10.5f, float nexusAttackRange = 1.8f, int initialCapacity = 128)
        {
            int capacity = initialCapacity > 0 ? initialCapacity : 128;
            _playerNexusX = playerNexusX;
            _enemyNexusX = enemyNexusX;
            _nexusAttackRangeSqr = nexusAttackRange * nexusAttackRange;
            _units = new List<CombatUnitState>(capacity);
            _idToIndex = new Dictionary<int, int>(capacity);
            _queryBuffer = new List<int>(capacity);
            _aoeBuffer = new List<int>(capacity);
        }

        public void Clear()
        {
            _units.Clear(); _idToIndex.Clear(); _queryBuffer.Clear(); _aoeBuffer.Clear();
        }

        public void AddUnit(in CombatUnitState unit)
        {
            if (_idToIndex.TryGetValue(unit.UnitId, out int existingIndex)) { _units[existingIndex] = unit; return; }
            _idToIndex.Add(unit.UnitId, _units.Count);
            _units.Add(unit);
        }

        public bool RemoveUnit(int unitId)
        {
            if (!_idToIndex.TryGetValue(unitId, out int index)) { return false; }
            RemoveAtSwapBack(index);
            return true;
        }

        public bool TryGetUnit(int unitId, out CombatUnitState unit)
        {
            if (_idToIndex.TryGetValue(unitId, out int index)) { unit = _units[index]; return true; }
            unit = default;
            return false;
        }

        public void UpdatePosition(int unitId, SimVector2 position)
        {
            if (!_idToIndex.TryGetValue(unitId, out int index)) { return; }
            CombatUnitState unit = _units[index];
            unit.Position = position;
            _units[index] = unit;
        }

        public bool ApplyEvolution(int unitId, StatModifier bonus)
        {
            if (!_idToIndex.TryGetValue(unitId, out int index)) { return false; }
            CombatUnitState unit = _units[index];
            int oldMaxHp = unit.MaxHp > 0 ? unit.MaxHp : 1;
            int newMaxHp = (int)Math.Round(StatModifier.Apply(oldMaxHp, bonus.FlatHealth, bonus.HealthMultiplier));
            if (newMaxHp < 1) { newMaxHp = 1; }

            int newCurrentHp = (int)Math.Round((double)unit.CurrentHp * newMaxHp / oldMaxHp);
            unit.MaxHp = newMaxHp;
            unit.CurrentHp = Math.Max(1, Math.Min(newMaxHp, newCurrentHp));
            unit.AttackDamage = (int)Math.Round(StatModifier.Apply(unit.AttackDamage, bonus.FlatDamage, bonus.DamageMultiplier));
            _units[index] = unit;
            return true;
        }

        public void Tick(int currentTick, SpatialHashGrid grid, MatchStateTracker matchState, List<CombatEvent> outEvents)
        {
            outEvents.Clear();
            if (matchState.Phase != MatchPhase.Playing) { return; }

            for (int i = 0; i < _units.Count; i++)
            {
                CombatUnitState unit = _units[i];
                if (!unit.IsAlive) { continue; }

                int targetIndex = FindNearestEnemyIndex(unit, grid);
                if (targetIndex >= 0)
                {
                    CombatUnitState target = _units[targetIndex];
                    unit.TargetUnitId = target.UnitId;
                    if (unit.Position.SqrDistanceTo(target.Position) <= unit.AttackRange * unit.AttackRange)
                    {
                        if (currentTick >= unit.NextAttackTick)
                        {
                            unit.NextAttackTick = currentTick + unit.AttackCooldownTicks;
                            ExecuteAttack(unit, targetIndex, target, grid, outEvents);
                        }
                    }
                    else
                    {
                        outEvents.Add(new CombatEvent(CombatEventKind.MoveOrdered, unit.UnitId, target.UnitId, unit.Team, unit.Position, target.Position, 0, 0f));
                    }
                }
                else
                {
                    unit.TargetUnitId = -1;
                    SimVector2 nexusPos = new SimVector2(unit.Team == TeamId.Player ? _enemyNexusX : _playerNexusX, unit.Position.Z);
                    if (unit.Position.SqrDistanceTo(nexusPos) <= _nexusAttackRangeSqr)
                    {
                        if (currentTick >= unit.NextAttackTick)
                        {
                            unit.NextAttackTick = currentTick + unit.AttackCooldownTicks;
                            if (unit.Team == TeamId.Player) { matchState.DamageEnemyNexus(unit.AttackDamage); }
                            else { matchState.DamagePlayerNexus(unit.AttackDamage); }
                            TeamId damagedTeam = unit.Team == TeamId.Player ? TeamId.Enemy : TeamId.Player;
                            outEvents.Add(new CombatEvent(CombatEventKind.NexusDamaged, unit.UnitId, -1, damagedTeam, unit.Position, nexusPos, unit.AttackDamage, 0f));
                            if (matchState.Phase != MatchPhase.Playing) { _units[i] = unit; break; }
                        }
                    }
                    else
                    {
                        outEvents.Add(new CombatEvent(CombatEventKind.MoveOrdered, unit.UnitId, -1, unit.Team, unit.Position, nexusPos, 0, 0f));
                    }
                }
                _units[i] = unit;
            }

            for (int i = _units.Count - 1; i >= 0; i--)
            {
                if (!_units[i].IsAlive) { RemoveAtSwapBack(i); }
            }
        }

        private int FindNearestEnemyIndex(in CombatUnitState unit, SpatialHashGrid grid)
        {
            grid.QueryRadius(unit.Position, unit.DetectionRadius, _queryBuffer);
            int bestIndex = -1;
            int bestId = int.MaxValue;
            float bestDistSqr = float.MaxValue;

            for (int i = 0; i < _queryBuffer.Count; i++)
            {
                if (!_idToIndex.TryGetValue(_queryBuffer[i], out int idx)) { continue; }
                CombatUnitState candidate = _units[idx];
                if (!candidate.IsAlive || candidate.Team == unit.Team) { continue; }

                float distSqr = unit.Position.SqrDistanceTo(candidate.Position);
                if (distSqr < bestDistSqr || (distSqr == bestDistSqr && candidate.UnitId < bestId))
                {
                    bestDistSqr = distSqr;
                    bestId = candidate.UnitId;
                    bestIndex = idx;
                }
            }

            return bestIndex;
        }

        private void ExecuteAttack(in CombatUnitState attacker, int targetIndex, in CombatUnitState target, SpatialHashGrid grid, List<CombatEvent> outEvents)
        {
            if (attacker.AttackKind == AttackKind.Projectile)
            {
                outEvents.Add(new CombatEvent(CombatEventKind.ProjectileFired, attacker.UnitId, target.UnitId, attacker.Team, attacker.Position, target.Position, attacker.AttackDamage, attacker.ProjectileSpeed));
            }
            else if (attacker.AttackKind == AttackKind.AreaOfEffect)
            {
                outEvents.Add(new CombatEvent(CombatEventKind.ProjectileFired, attacker.UnitId, target.UnitId, attacker.Team, attacker.Position, target.Position, attacker.AttackDamage, attacker.ProjectileSpeed));
                grid.QueryRadius(target.Position, attacker.AoeRadius, _aoeBuffer);
                for (int i = 0; i < _aoeBuffer.Count; i++)
                {
                    if (_idToIndex.TryGetValue(_aoeBuffer[i], out int hitIdx) && _units[hitIdx].IsAlive && _units[hitIdx].Team != attacker.Team)
                    {
                        ApplyDamage(attacker.UnitId, hitIdx, attacker.AttackDamage, outEvents);
                    }
                }
                return;
            }

            ApplyDamage(attacker.UnitId, targetIndex, attacker.AttackDamage, outEvents);
        }

        private void ApplyDamage(int sourceUnitId, int targetIndex, int damage, List<CombatEvent> outEvents)
        {
            CombatUnitState target = _units[targetIndex];
            target.CurrentHp -= damage;
            outEvents.Add(new CombatEvent(CombatEventKind.UnitDamaged, sourceUnitId, target.UnitId, target.Team, target.Position, target.Position, damage, 0f));
            if (target.CurrentHp <= 0)
            {
                target.CurrentHp = 0;
                target.IsAlive = false;
                outEvents.Add(new CombatEvent(CombatEventKind.UnitDied, sourceUnitId, target.UnitId, target.Team, target.Position, target.Position, 0, 0f));
            }
            _units[targetIndex] = target;
        }

        private void RemoveAtSwapBack(int index)
        {
            int lastIndex = _units.Count - 1;
            int removedId = _units[index].UnitId;
            if (index != lastIndex)
            {
                CombatUnitState lastUnit = _units[lastIndex];
                _units[index] = lastUnit;
                _idToIndex[lastUnit.UnitId] = index;
            }
            _units.RemoveAt(lastIndex);
            _idToIndex.Remove(removedId);
        }
    }
}
