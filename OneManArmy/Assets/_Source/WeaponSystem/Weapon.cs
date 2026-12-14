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

        public void Tick(float deltaTime, Vector3 origin, Vector3? manualAim)
        {
            _cooldown -= deltaTime;
            _searchDelay -= deltaTime;
            if (_cooldown > 0f)
                return;

            Vector3? direction = manualAim;
            if (!direction.HasValue)
            {
                if (_searchDelay > 0f || _targets.Count == 0)
                    return;

                direction = TargetSelector.NearestDirection(_targets, origin, Config.Range);
                if (!direction.HasValue)
                {
                    _searchDelay = 0.05f;
                    return;
                }
            }

            Vector3 attackOrigin = _attack.Execute(Config, origin, direction.Value);
            _cooldown = Config.Interval;
            _searchDelay = 0f;
            AttackPerformed?.Invoke(attackOrigin, direction.Value);
        }
    }
}
