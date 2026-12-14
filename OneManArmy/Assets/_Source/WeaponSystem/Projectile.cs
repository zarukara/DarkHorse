using CombatSystem;
using UnityEngine;

namespace WeaponSystem
{
    public enum ShotTarget { Enemies, Player }

    public sealed class Projectile : MonoBehaviour
    {
        [SerializeField] private Renderer _body;
        [SerializeField] private Material _friendly;
        [SerializeField] private Material _hostile;
        [SerializeField] private LayerMask _againstEnemies;
        [SerializeField] private LayerMask _againstPlayer;
        [SerializeField, Min(0.01f)] private float _radius = 0.15f;
        [SerializeField, Min(0.1f)] private float _height = 0.8f;

        private readonly Collider[] _overlap = new Collider[1];
        private Vector3 _direction;
        private int _mask;
        private int _damage;
        private float _speed;
        private float _remaining;

        public void Launch(ShotTarget target, Vector3 origin, Vector3 direction, int damage, float speed, float range)
        {
            bool friendly = target == ShotTarget.Enemies;
            _body.sharedMaterial = friendly ? _friendly : _hostile;
            _mask = friendly ? _againstEnemies : _againstPlayer;
            transform.position = origin + Vector3.up * _height;
            _direction = direction.normalized;
            _damage = damage;
            _speed = speed;
            _remaining = range;
            gameObject.SetActive(true);
        }

        public bool Advance(float deltaTime)
        {
            Vector3 position = transform.position;
            float distance = Mathf.Min(_speed * deltaTime, _remaining);

            // SphereCast skips colliders already touching the sphere at the origin.
            if (Physics.OverlapSphereNonAlloc(position, _radius, _overlap, _mask, QueryTriggerInteraction.Collide) > 0)
                return Impact(_overlap[0]);

            if (Physics.SphereCast(position, _radius, _direction, out var hit, distance, _mask, QueryTriggerInteraction.Collide))
                return Impact(hit.collider);

            transform.position = position + _direction * distance;
            _remaining -= distance;
            return _remaining > 0f;
        }

        private bool Impact(Collider obstacle)
        {
            if (obstacle.TryGetComponent(out Combatant target))
                target.Health.Damage(_damage);
            return false;
        }
    }
}
