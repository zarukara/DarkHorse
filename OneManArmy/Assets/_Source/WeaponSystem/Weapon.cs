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

        private readonly bool[] _purchased;
        private float _damage, _interval, _range, _arc, _projectileSpeed;

        public WeaponConfig Config { get; }
        public int Level { get; private set; } = 1;
        public int Experience { get; private set; }
        public int RequiredExperience => Config.ExperienceFor(Level);
        public long InvestedGold { get; private set; }
        public WeaponStats Stats { get; private set; }
        public event Action<Vector3, Vector3> AttackPerformed;

        public Weapon(WeaponConfig config, IAttack attack, IEnemyTargets targets)
        {
            Config = config;
            _attack = attack;
            _targets = targets;
            _purchased = new bool[config.Upgrades.Length];
            RefreshStats();
        }

        internal Weapon Copy()
        {
            var copy = new Weapon(Config, _attack, _targets);
            copy.Level = Level;
            copy.Experience = Experience;
            for (int i = 0; i < _purchased.Length; i++)
                if (_purchased[i]) copy.Apply(i);
            return copy;
        }

        internal void EarnExperience(int amount)
        {
            while (amount > 0 && RequiredExperience > 0)
            {
                int required = RequiredExperience;
                int gain = Math.Min(amount, required - Experience);
                amount -= gain;
                Experience += gain;
                if (Experience < required) return;
                Experience = 0;
                Level++;
            }
        }

        public bool Purchased(int index) => _purchased[index];

        public bool CanUpgrade(int index) =>
            index >= 0 && index < _purchased.Length && !_purchased[index] &&
            Level >= Config.Upgrades[index].Level;

        internal void Apply(int index)
        {
            var upgrade = Config.Upgrades[index];
            switch (upgrade.Stat)
            {
                case WeaponStat.Damage: _damage += upgrade.Bonus; break;
                case WeaponStat.Interval: _interval += upgrade.Bonus; break;
                case WeaponStat.Range: _range += upgrade.Bonus; break;
                case WeaponStat.Arc: _arc += upgrade.Bonus; break;
                case WeaponStat.ProjectileSpeed: _projectileSpeed += upgrade.Bonus; break;
            }
            _purchased[index] = true;
            InvestedGold += upgrade.Price;
            RefreshStats();
        }

        private void RefreshStats() =>
            Stats = new WeaponStats(Config, _damage, _interval, _range, _arc, _projectileSpeed);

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
            Vector3? direction = manualAim ?? TargetSelector.NearestDirection(_targets, origin, Stats.Range);
            if (!ready)
                return direction;

            if (!direction.HasValue)
            {
                if (_targets.Count > 0)
                    _searchDelay = 0.05f;
                return null;
            }

            Vector3 attackOrigin = _attack.Execute(Stats, origin, direction.Value);
            _cooldown = Stats.Interval;
            _searchDelay = 0f;
            AttackPerformed?.Invoke(attackOrigin, direction.Value);
            return direction;
        }
    }
}
