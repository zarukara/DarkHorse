using System.Collections.Generic;
using CombatSystem;
using UnityEngine;
using WeaponSystem;

namespace EnemySystem
{
    internal sealed class RangedBehaviour : IEnemyBehaviour
    {
        private readonly EnemyConfig _config;
        private EnemyStats _stats;
        private readonly ProjectilePool _shots;
        private readonly IReadOnlyList<Enemy> _enemies;
        private Vector3 _destination;
        private float _extent;
        private float _routeTime;
        private float _cooldown;

        public RangedBehaviour(EnemyConfig config, ProjectilePool shots, IReadOnlyList<Enemy> enemies)
        {
            _config = config;
            _shots = shots;
            _enemies = enemies;
        }

        public void Reset(float extent, EnemyStats stats)
        {
            _stats = stats;
            _extent = extent;
            _destination = Vector3.zero;
            _routeTime = 0f;
            _cooldown = 0f;
        }

        public Vector3 Step(Combatant actor, Combatant player, float deltaTime)
        {
            Vector3 position = actor.Position;
            Vector3 target = player.Position;
            Vector3 offset = target - position;
            float rangeSquared = _config.AttackRange * _config.AttackRange;

            _cooldown -= deltaTime;
            if (_cooldown <= 0f && offset.sqrMagnitude <= rangeSquared)
            {
                Vector3 direction = offset.sqrMagnitude > 0.0001f ? offset.normalized : Vector3.forward;
                _shots.Fire(ShotTarget.Player, position, direction, _stats.Damage,
                    _config.ProjectileSpeed, _config.AttackRange);
                if (actor.Pose)
                    actor.Pose.Strike(0.42f, 1.4f);
                _cooldown = _config.Interval;
            }

            // Keep a world-space destination even when the player gets closer.
            _routeTime -= deltaTime;
            if (_routeTime <= 0f || (_destination - position).sqrMagnitude < 0.09f ||
                (_destination - target).sqrMagnitude > rangeSquared)
            {
                _destination = ChoosePosition(position, target);
                _routeTime = _config.RouteSeconds * Random.Range(0.8f, 1.2f);
            }

            return Vector3.ClampMagnitude(_destination - position, _stats.Speed * deltaTime);
        }

        private Vector3 ChoosePosition(Vector3 position, Vector3 target)
        {
            float outer = Mathf.Min(_config.AttackRange * 0.95f, _config.PreferredDistance + _config.DistanceTolerance);
            float inner = Mathf.Clamp(_config.PreferredDistance - _config.DistanceTolerance, 0f, outer);
            Vector3 best = position;
            float bestScore = float.NegativeInfinity;

            // Compare short routes only when a new position is needed.
            for (int i = 0; i < 12; i++)
            {
                float angle = Random.Range(0f, 2f * Mathf.PI);
                float distance = Random.Range(inner, outer);
                Vector3 point = target + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
                point.x = Mathf.Clamp(point.x, -_extent, _extent);
                point.z = Mathf.Clamp(point.z, -_extent, _extent);

                Vector3 travel = point - position;
                float length = travel.magnitude;
                Vector3 direction = length > 0.001f ? travel / length : Vector3.zero;
                Vector3 toPlayer = target - position;
                float along = Mathf.Clamp(Vector3.Dot(toPlayer, direction), 0f, length);
                float clearance = (toPlayer - direction * along).magnitude;

                // Prefer open flanks, avoiding short hops and paths through the player.
                float score = FreeSpace(point) + Mathf.Min(clearance, inner)
                    + Mathf.Min(length, _stats.Speed * _config.RouteSeconds)
                    - Mathf.Max(0f, inner - (point - target).magnitude);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = point;
                }
            }

            return best;
        }

        private float FreeSpace(Vector3 point)
        {
            float nearest = _config.PositionSpacing * _config.PositionSpacing;
            for (int i = 0; i < _enemies.Count; i++)
            {
                if (_enemies[i].Behaviour is RangedBehaviour other && other != this && other._routeTime > 0f)
                    nearest = Mathf.Min(nearest, (point - other._destination).sqrMagnitude);
            }
            return Mathf.Sqrt(nearest);
        }
    }
}
