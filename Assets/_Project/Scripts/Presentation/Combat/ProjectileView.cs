using System;
using UnityEngine;

namespace EvoSummon.Presentation.Combat
{
    /// <summary>
    /// Pooled 3D projectile bolt that travels linearly from start to target and returns to its pool on arrival.
    /// </summary>
    public sealed class ProjectileView : MonoBehaviour
    {
        private Transform _transform;
        private Renderer _renderer;
        private MaterialPropertyBlock _propertyBlock;
        private int _baseColorShaderId;
        private Action<ProjectileView> _onFinished;
        private Vector3 _endPos;
        private float _speed;
        private bool _isActive;

        private void Awake()
        {
            _transform = transform;
            _renderer = GetComponentInChildren<Renderer>();
            _propertyBlock = new MaterialPropertyBlock();
            _baseColorShaderId = Shader.PropertyToID("_BaseColor");
        }

        private void OnDestroy()
        {
            _onFinished = null;
            _renderer = null;
            _propertyBlock = null;
            _isActive = false;
        }

        public void Initialize(Action<ProjectileView> onFinished)
        {
            _onFinished = onFinished;
        }

        public void Launch(Vector3 start, Vector3 end, float speed, Color tint)
        {
            _endPos = end;
            _speed = speed > 0.1f ? speed : 16f;
            _isActive = true;

            if (_transform != null)
            {
                _transform.position = start;
                Vector3 dir = end - start;
                if (dir.sqrMagnitude > 0.0001f)
                {
                    _transform.rotation = Quaternion.LookRotation(dir);
                }
            }

            if (_renderer != null && _propertyBlock != null)
            {
                _propertyBlock.SetColor(_baseColorShaderId, tint);
                _renderer.SetPropertyBlock(_propertyBlock);
            }

            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }
        }

        private void Update()
        {
            if (!_isActive || _transform == null) return;

            Vector3 current = _transform.position;
            float step = _speed * Time.deltaTime;
            Vector3 next = Vector3.MoveTowards(current, _endPos, step);
            _transform.position = next;

            if ((_endPos - next).sqrMagnitude <= 0.01f)
            {
                _isActive = false;
                if (_onFinished != null) _onFinished.Invoke(this);
                else gameObject.SetActive(false);
            }
        }
    }
}
