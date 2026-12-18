using EvoSummon.Core.Simulation;
using EvoSummon.Data.Units;
using UnityEngine;
using UnityEngine.AI;

namespace EvoSummon.Presentation.Units
{
    /// <summary>
    /// Bridges <see cref="NavMeshAgent"/> steering and <see cref="SimVector2"/> coordinates
    /// with distance and tick-interval repath throttling for 0 B steady-state GC.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class UnitNavSyncBehaviour : MonoBehaviour
    {
        [Header("Repath Throttling")]
        [Min(0.01f)]
        [SerializeField] private float _repathDistanceThreshold = 0.25f;
        [Min(0)]
        [SerializeField] private int _minTicksBetweenRepaths = 2;

        private NavMeshAgent _agent;
        private Transform _transform;
        private SimVector2 _lastDestination;
        private bool _hasDestination;
        private int _lastRepathTick = int.MinValue;
        private int _fallbackTick;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _transform = transform;
        }

        public void ApplyStats(UnitStatsSO stats)
        {
            if (stats == null || _agent == null)
            {
                return;
            }

            _agent.speed = stats.MoveSpeed;
            _agent.stoppingDistance = stats.StoppingDistance;
        }

        public void ApplyMoveSpeed(float moveSpeed)
        {
            if (_agent != null && moveSpeed > 0f && !float.IsInfinity(moveSpeed))
            {
                _agent.speed = moveSpeed;
            }
        }

        public void WarpTo(SimVector2 spawnPos, float yHeight = 0f)
        {
            _hasDestination = false;
            _lastDestination = default;
            _lastRepathTick = int.MinValue;
            _fallbackTick = 0;

            Vector3 worldPos = new Vector3(spawnPos.X, yHeight, spawnPos.Z);
            if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh)
            {
                if (_agent.hasPath)
                {
                    _agent.ResetPath();
                }

                _agent.Warp(worldPos);
            }
            else if (_transform != null)
            {
                _transform.position = worldPos;
            }
        }

        public bool ApplyDestination(SimVector2 targetPos, int currentTick, bool force = false)
        {
            if (_agent == null || _transform == null || !_agent.isActiveAndEnabled || !_agent.isOnNavMesh)
            {
                return false;
            }

            if (!force && _hasDestination)
            {
                float threshold = _repathDistanceThreshold > 0.01f ? _repathDistanceThreshold : 0.01f;
                float sqrDelta = _lastDestination.SqrDistanceTo(targetPos);
                if (sqrDelta < (threshold * threshold))
                {
                    return false;
                }

                int minTicks = _minTicksBetweenRepaths >= 0 ? _minTicksBetweenRepaths : 0;
                if (((long)currentTick - _lastRepathTick) < minTicks)
                {
                    return false;
                }
            }

            Vector3 destination = new Vector3(targetPos.X, _transform.position.y, targetPos.Z);
            if (!_agent.SetDestination(destination))
            {
                return false;
            }

            _lastDestination = targetPos;
            _hasDestination = true;
            _lastRepathTick = currentTick;
            return true;
        }

        public bool ApplyDestination(SimVector2 targetPos, bool force = false)
        {
            return ApplyDestination(targetPos, _fallbackTick++, force);
        }

        public bool TryReadPosition(out SimVector2 pos)
        {
            if (_transform == null)
            {
                pos = default;
                return false;
            }

            Vector3 position = _transform.position;
            pos = new SimVector2(position.x, position.z);
            return true;
        }
    }
}
