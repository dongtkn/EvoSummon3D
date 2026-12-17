using UnityEngine;

namespace EvoSummon.Presentation.Camera
{
    /// <summary>
    /// Static top-down tactical camera positioned at a fixed angle over the arena
    /// with zero per-frame Update overhead and zero runtime heap allocations.
    /// </summary>
    public sealed class TopDownCameraBehaviour : MonoBehaviour
    {
        [Header("Top-Down Framing")]
        [Range(15f, 89f)]
        [SerializeField] private float _pitchDegrees = 50f;
        [SerializeField] private float _yawDegrees = 0f;
        [Min(5f)]
        [SerializeField] private float _distance = 22f;
        [SerializeField] private Vector3 _arenaCenter = Vector3.zero;

        private Transform _transform;

        private void Awake()
        {
            _transform = transform;
            FocusArena(_arenaCenter);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            FocusArena(_arenaCenter);
        }
#endif

        public void FocusArena(Vector3 center)
        {
            _arenaCenter = center;
            float pitch = Mathf.Clamp(_pitchDegrees, 15f, 89f);
            float distance = Mathf.Max(5f, _distance);

            Quaternion rotation = Quaternion.Euler(pitch, _yawDegrees, 0f);
            Vector3 viewForward = rotation * Vector3.forward;

            Transform targetTransform = _transform != null ? _transform : transform;
            targetTransform.SetPositionAndRotation(center - (viewForward * distance), rotation);
        }
    }
}
