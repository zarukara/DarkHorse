using System;
using CombatSystem;
using UnityEngine;

namespace WeaponSystem
{
    public sealed class Weapon
    {
        private readonly IAttack _attack;
        private readonly IEnemyTargets _targets;
        private float _cooldown;
        private float _searchDelay;

        public WeaponConfig Config { get; }
        public event Action<Vector3, Vector3> AttackPerformed;

        public Weapon(WeaponConfig config, IAttack attack, IEnemyTargets targets)
        {
            Config = config;
            _attack = attack;
            _targets = targets;
        }

        public void Reset()
        {
            _cooldown = 0f;
            _searchDelay = 0f;
        }

        public Vector3? Tick(float deltaTime, Vector3 origin, Vector3? manualAim, bool trackAim = false)
        {
            _cooldown -= deltaTime;
            _searchDelay -= deltaTime;
            bool ready = _cooldown <= 0f && (manualAim.HasValue || _searchDelay <= 0f);
            if (!ready && !trackAim)
                return null;

            // Tracking shares the attack's exact direction, but never bypasses its timers.
            Vector3? direction = manualAim ?? TargetSelector.NearestDirection(_targets, origin, Config.Range);
            if (!ready)
                return direction;

            if (!direction.HasValue)
            {
                if (_targets.Count > 0)
                    _searchDelay = 0.05f;
                return null;
            }

            Vector3 attackOrigin = _attack.Execute(Config, origin, direction.Value);
            _cooldown = Config.Interval;
            _searchDelay = 0f;
            AttackPerformed?.Invoke(attackOrigin, direction.Value);
            return direction;
        }
    }
}
