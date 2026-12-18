using EvoSummon.Core.Simulation;
using EvoSummon.Presentation.Units;
using UnityEngine;

namespace EvoSummon.Presentation.Input
{
    /// <summary>
    /// Converts screen-space card drop coordinates into 3D arena positions or target unit IDs
    /// using pre-allocated <see cref="Physics.RaycastNonAlloc"/> queries (0 B GC).
    /// </summary>
    public sealed class ArenaCardInputBehaviour : MonoBehaviour
    {
        [Header("Picking Configuration")]
        [SerializeField] private UnityEngine.Camera _arenaCamera = null;
        [SerializeField] private LayerMask _unitLayerMask = 0;
        [SerializeField] private LayerMask _groundLayerMask = ~0;
        [Min(1f)]
        [SerializeField] private float _maxRayDistance = 120f;

        private readonly RaycastHit[] _hitBuffer = new RaycastHit[16];

        private void Awake()
        {
            if (_arenaCamera == null) _arenaCamera = UnityEngine.Camera.main;
        }

        public bool TryPickArena(Vector2 screenPos, out SimVector2 worldPos, out int hitUnitId)
        {
            worldPos = default;
            hitUnitId = -1;
            if (_arenaCamera == null || float.IsNaN(screenPos.x) || float.IsNaN(screenPos.y)) return false;

            float rayDistance = _maxRayDistance > 1f ? _maxRayDistance : 1f;
            Ray ray = _arenaCamera.ScreenPointToRay(new Vector3(screenPos.x, screenPos.y, 0f));

            if (TryPickUnit(ray, rayDistance, out worldPos, out hitUnitId)) return true;
            return TryPickGround(ray, rayDistance, out worldPos);
        }

        private bool TryPickUnit(Ray ray, float rayDistance, out SimVector2 worldPos, out int hitUnitId)
        {
            worldPos = default;
            hitUnitId = -1;
            if (_unitLayerMask.value == 0) return false;

            int hitCount = Physics.RaycastNonAlloc(ray, _hitBuffer, rayDistance, _unitLayerMask);
            if (hitCount <= 0) return false;

            int count = hitCount < _hitBuffer.Length ? hitCount : _hitBuffer.Length;
            float bestDistance = float.MaxValue;
            UnitView bestUnit = null;
            SimVector2 bestPos = default;

            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = _hitBuffer[i];
                if (hit.collider == null || hit.distance >= bestDistance) continue;
                if (!hit.collider.TryGetComponent(out UnitView unit) || !unit.IsActiveInArena) continue;

                bestDistance = hit.distance;
                bestUnit = unit;
                if (unit.NavSync == null || !unit.NavSync.TryReadPosition(out bestPos))
                    bestPos = new SimVector2(hit.point.x, hit.point.z);
            }

            if (bestUnit == null) return false;
            worldPos = bestPos;
            hitUnitId = bestUnit.UnitId;
            return true;
        }

        private bool TryPickGround(Ray ray, float rayDistance, out SimVector2 worldPos)
        {
            worldPos = default;
            if (_groundLayerMask.value == 0) return false;

            int hitCount = Physics.RaycastNonAlloc(ray, _hitBuffer, rayDistance, _groundLayerMask);
            if (hitCount <= 0) return false;

            int count = hitCount < _hitBuffer.Length ? hitCount : _hitBuffer.Length;
            int bestIndex = 0;
            float bestDistance = _hitBuffer[0].distance;
            for (int i = 1; i < count; i++)
            {
                if (_hitBuffer[i].distance < bestDistance)
                {
                    bestDistance = _hitBuffer[i].distance;
                    bestIndex = i;
                }
            }

            Vector3 point = _hitBuffer[bestIndex].point;
            worldPos = new SimVector2(point.x, point.z);
            return true;
        }
    }
}
