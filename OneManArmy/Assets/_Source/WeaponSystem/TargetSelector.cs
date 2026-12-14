using CombatSystem;
using UnityEngine;

namespace WeaponSystem
{
    public static class TargetSelector
    {
        public static Vector3? NearestDirection(IEnemyTargets enemies, Vector3 origin, float range)
        {
            float best = range * range;
            Vector3? direction = null;
            for (int i = 0; i < enemies.Count; i++)
            {
                Combatant enemy = enemies[i];
                if (!enemy.Health.IsAlive)
                    continue;

                Vector3 offset = enemy.Position - origin;
                float squared = offset.sqrMagnitude;
                if (squared > best)
                    continue;

                best = squared;
                direction = offset;
            }

            if (!direction.HasValue)
                return null;
            return best < 1e-10f ? Vector3.forward : direction.Value.normalized;
        }
    }
}
