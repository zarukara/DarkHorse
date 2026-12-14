using UnityEngine;

namespace CombatSystem
{
    public sealed class Combatant : MonoBehaviour
    {
        [SerializeField] private Renderer _body;
        [SerializeField, Min(0.01f)] private float _flashDuration = 0.1f;
        [SerializeField] private Color _hitColor = Color.white;
        [SerializeField] private Color _windupColor = Color.yellow;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock _tint;
        private float _flashUntil;
        private bool _preparing;

        public Health Health { get; } = new(1);
        public Vector3 Position => transform.position;

        private void Awake()
        {
            _tint = new MaterialPropertyBlock();
            Health.HealthChanged += OnHealthChanged;
        }

        private void OnDestroy() => Health.HealthChanged -= OnHealthChanged;

        public void Respawn(int maximum, Vector3 position)
        {
            transform.SetPositionAndRotation(position, Quaternion.identity);
            Health.Reset(maximum);
            _flashUntil = 0f;
            _preparing = false;
            _body.SetPropertyBlock(null);
            enabled = false;
        }

        public void ShowWindup(bool preparing)
        {
            _preparing = preparing;
            if (!enabled)
                RestoreColor();
        }

        private void OnHealthChanged(int previous, int current)
        {
            if (current >= previous)
                return;

            _flashUntil = Time.time + _flashDuration;
            SetColor(_hitColor);
            enabled = true;
        }

        private void Update()
        {
            if (Time.time < _flashUntil)
                return;

            RestoreColor();
            enabled = false;
        }

        private void RestoreColor()
        {
            if (_preparing)
                SetColor(_windupColor);
            else
                _body.SetPropertyBlock(null);
        }

        private void SetColor(Color value)
        {
            _tint.SetColor(BaseColor, value);
            _body.SetPropertyBlock(_tint);
        }
    }
}
