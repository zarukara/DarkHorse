using System.Collections.Generic;
using CombatSystem;
using UnityEngine;

namespace WeaponSystem
{
    public sealed class WeaponInventory
    {
        private readonly IEnemyTargets _targets;
        private readonly MeleeAttack _melee;
        private readonly RangedAttack _ranged;
        private readonly List<Weapon> _weapons = new();
        private readonly List<Weapon> _checkpoint = new();

        public IReadOnlyList<Weapon> Weapons => _weapons;

        public WeaponInventory(WeaponConfig[] startingWeapons, IEnemyTargets targets, ProjectilePool shots)
        {
            _targets = targets;
            _melee = new MeleeAttack(targets);
            _ranged = new RangedAttack(shots);
            foreach (var config in startingWeapons)
                Equip(config, _weapons.Count);
        }

        public void Equip(WeaponConfig config, int slot)
        {
            var item = new Weapon(config, config.Type == AttackType.Melee ? _melee : _ranged, _targets);
            if (slot == _weapons.Count) _weapons.Add(item);
            else _weapons[slot] = item;
        }

        public int IndexOf(Weapon item) => _weapons.IndexOf(item);

        public void Remove(int slot) => _weapons.RemoveAt(slot);

        public bool TryUpgrade(Weapon item, int index)
        {
            if (!_weapons.Contains(item) || !item.CanUpgrade(index)) return false;
            item.Apply(index);
            return true;
        }

        public void EarnExperience(int amount)
        {
            foreach (var weapon in _weapons)
                weapon.EarnExperience(amount);
        }

        public void SaveCheckpoint()
        {
            _checkpoint.Clear();
            foreach (var weapon in _weapons)
                _checkpoint.Add(weapon.Copy());
        }

        public void RestoreCheckpoint()
        {
            _weapons.Clear();
            foreach (var weapon in _checkpoint)
                _weapons.Add(weapon.Copy());
        }

        public Vector3? Tick(float deltaTime, Vector3 origin, Vector3? manualAim)
        {
            if (_weapons.Count == 0) return null;
            Vector3? primaryAim = _weapons[0].Tick(deltaTime, origin, manualAim, trackAim: true);
            for (int i = 1; i < _weapons.Count; i++)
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
