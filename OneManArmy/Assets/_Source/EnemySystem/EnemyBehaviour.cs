using CombatSystem;
using UnityEngine;

namespace EnemySystem
{
    internal interface IEnemyBehaviour
    {
        void Reset(float extent, EnemyStats stats);
        Vector3 Step(Combatant actor, Combatant player, float deltaTime);
    }

    internal sealed class MeleeBehaviour : IEnemyBehaviour
    {
        private readonly EnemyConfig _config;
        private EnemyStats _stats;
        private float _cooldown;
        private float _windup;
        private bool _preparing;

        public MeleeBehaviour(EnemyConfig config) => _config = config;

        public void Reset(float extent, EnemyStats stats)
        {
            _stats = stats;
            _cooldown = 0f;
            _windup = 0f;
            _preparing = false;
        }

        public Vector3 Step(Combatant actor, Combatant player, float deltaTime)
        {
            Vector3 offset = player.Position - actor.Position;
            bool inReach = offset.sqrMagnitude <= _config.AttackRange * _config.AttackRange;
            _cooldown -= deltaTime;
            if (_preparing)
            {
                _windup -= deltaTime;
                if (_windup <= 0f)
                {
                    _preparing = false;
                    actor.ShowWindup(false);
                    if (inReach)
                        player.Health.Damage(_stats.Damage);
                }
                return Vector3.zero;
            }

            if (!inReach)
                return offset.normalized * Mathf.Min(_stats.Speed * deltaTime, offset.magnitude);

            if (_cooldown <= 0f)
            {
                _preparing = true;
                _windup = _config.Windup;
                _cooldown = _config.Interval;
                actor.ShowWindup(true);
                if (actor.Pose)
                    actor.Pose.Strike(0.16f, 0.53f / Mathf.Max(0.1f, _windup));
            }
            return Vector3.zero;
        }
    }
}
