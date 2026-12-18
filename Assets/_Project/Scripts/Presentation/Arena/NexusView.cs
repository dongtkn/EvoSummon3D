using UnityEngine;

namespace EvoSummon.Presentation.Arena
{
    /// <summary>
    /// 3D Nexus presentation view providing allocation-free hit-flash feedback via MaterialPropertyBlock.
    /// </summary>
    public sealed class NexusView : MonoBehaviour
    {
        [SerializeField] private Color _baseColor = Color.white;
        [SerializeField] private Color _hitFlashColor = new Color(1f, 0.35f, 0.35f, 1f);
        [Min(0.01f)]
        [SerializeField] private float _flashDuration = 0.14f;

        private Renderer _renderer;
        private MaterialPropertyBlock _propertyBlock;
        private int _baseColorShaderId;
        private float _flashTimer;

        private void Awake()
        {
            _renderer = GetComponentInChildren<Renderer>();
            _propertyBlock = new MaterialPropertyBlock();
            _baseColorShaderId = Shader.PropertyToID("_BaseColor");
            ApplyColor(_baseColor);
        }

        private void OnDestroy()
        {
            _renderer = null;
            _propertyBlock = null;
            _flashTimer = 0f;
        }

        public void TriggerHitFlash()
        {
            _flashTimer = _flashDuration > 0.01f ? _flashDuration : 0.14f;
            ApplyColor(_hitFlashColor);
        }

        public void ResetVisual()
        {
            _flashTimer = 0f;
            ApplyColor(_baseColor);
        }

        private void Update()
        {
            if (_flashTimer <= 0f) return;

            _flashTimer -= Time.deltaTime;
            if (_flashTimer <= 0f)
            {
                _flashTimer = 0f;
                ApplyColor(_baseColor);
            }
        }

        private void ApplyColor(Color color)
        {
            if (_renderer == null || _propertyBlock == null) return;
            _propertyBlock.SetColor(_baseColorShaderId, color);
            _renderer.SetPropertyBlock(_propertyBlock);
        }
    }
}
