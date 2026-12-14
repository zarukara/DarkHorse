using CombatSystem;
using UnityEngine;

namespace WeaponSystem
{
    public interface IAttack
    {
        // Return the world-space origin actually used by the attack.
        Vector3 Execute(WeaponConfig config, Vector3 origin, Vector3 direction);
    }

    public sealed class MeleeAttack : IAttack
    {
        private readonly IEnemyTargets _targets;

        public MeleeAttack(IEnemyTargets targets) => _targets = targets;

        public Vector3 Execute(WeaponConfig config, Vector3 origin, Vector3 direction)
        {
            float threshold = Mathf.Cos(config.Arc * 0.5f * Mathf.Deg2Rad);
            float rangeSquared = config.Range * config.Range;
            for (int i = 0; i < _targets.Count; i++)
            {
                Combatant enemy = _targets[i];
                Vector3 offset = enemy.Position - origin;
                if (!enemy.Health.IsAlive || offset.sqrMagnitude > rangeSquared)
                    continue;

                if (offset.sqrMagnitude < 1e-10f || Vector3.Dot(direction, offset.normalized) >= threshold - 0.00001f)
                    enemy.Health.Damage(config.Damage);
            }
            return origin;
        }
    }

    public sealed class RangedAttack : IAttack
    {
        private readonly ProjectilePool _shots;

        public RangedAttack(ProjectilePool shots) => _shots = shots;

        public Vector3 Execute(WeaponConfig config, Vector3 origin, Vector3 direction)
        {
            return _shots.Fire(ShotTarget.Enemies, origin, direction, config.Damage, config.ProjectileSpeed, config.Range);
        }
    }
}
