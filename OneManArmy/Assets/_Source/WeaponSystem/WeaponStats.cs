using UnityEngine;

namespace WeaponSystem
{
    // A value snapshot keeps both the attack and its presentation on the same numbers.
    public readonly struct WeaponStats
    {
        public readonly int Damage;
        public readonly float Interval, Range, Arc, ProjectileSpeed;

        public WeaponStats(WeaponConfig config, float damage, float interval, float range,
            float arc, float projectileSpeed)
        {
            Damage = Mathf.Max(1, Mathf.RoundToInt(config.Damage + damage));
            Interval = Mathf.Max(0.01f, config.Interval + interval);
            Range = Mathf.Max(0.1f, config.Range + range);
            Arc = Mathf.Clamp(config.Arc + arc, 1f, 360f);
            ProjectileSpeed = Mathf.Max(0.1f, config.ProjectileSpeed + projectileSpeed);
        }
    }
}
