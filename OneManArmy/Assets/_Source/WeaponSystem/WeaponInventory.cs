using System.Collections.Generic;
using CombatSystem;
using UnityEngine;

namespace WeaponSystem
{
    public sealed class WeaponInventory
    {
        private readonly Weapon[] _weapons;
        public IReadOnlyList<Weapon> Weapons => _weapons;

        public WeaponInventory(WeaponConfig[] startingWeapons, IEnemyTargets targets, ProjectilePool shots)
        {
            var melee = new MeleeAttack(targets);
            var ranged = new RangedAttack(shots);
            _weapons = new Weapon[startingWeapons.Length];
            for (int i = 0; i < _weapons.Length; i++)
            {
                WeaponConfig config = startingWeapons[i];
                _weapons[i] = new Weapon(config, config.Type == AttackType.Melee ? melee : ranged, targets);
            }
        }

        public Vector3? Tick(float deltaTime, Vector3 origin, Vector3? manualAim)
        {
            if (_weapons.Length == 0)
                return null;

            Vector3? primaryAim = _weapons[0].Tick(deltaTime, origin, manualAim, trackAim: true);
            for (int i = 1; i < _weapons.Length; i++)
                _weapons[i].Tick(deltaTime, origin, manualAim);
            return primaryAim;
        }

        public void Reset()
        {
            foreach (Weapon weapon in _weapons)
                weapon.Reset();
        }
    }
}
