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

        public void Tick(float deltaTime, Vector3 origin, Vector3? manualAim)
        {
            foreach (Weapon weapon in _weapons)
                weapon.Tick(deltaTime, origin, manualAim);
        }

        public void Reset()
        {
            foreach (Weapon weapon in _weapons)
                weapon.Reset();
        }
    }
}
