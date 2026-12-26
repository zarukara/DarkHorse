using System;
using System.Collections.Generic;
using WeaponSystem;

namespace CoreSystem
{
    public enum UpgradeStage { None, Character, Weapons, Shop }

    public sealed class WeaponOffer
    {
        public WeaponConfig Config { get; }
        public int Price => Config.Price;
        public bool Sold { get; internal set; }

        internal WeaponOffer(WeaponConfig config) => Config = config;
    }

    // One transaction boundary for all purchases. Views cannot charge the wallet themselves.
    public sealed class RunUpgrades
    {
        private readonly RunProgress _progress;
        private readonly ProgressionConfig _config;
        private readonly WeaponInventory _inventory;
        private readonly LoadoutConfig _catalog;
        private readonly List<WeaponOffer> _offers = new();
        private readonly Random _random = new();
        private int _stockWave;

        public UpgradeStage Stage { get; private set; }
        public HeroSkills Skills { get; }
        public IReadOnlyList<WeaponOffer> Offers => _offers;
        public IReadOnlyList<Weapon> Weapons => _inventory.Weapons;
        public bool Full => Weapons.Count >= Skills.Capacity;

        public RunUpgrades(RunProgress progress, ProgressionConfig config, WeaponInventory inventory,
            LoadoutConfig catalog, HeroSkills skills)
        {
            _progress = progress;
            _config = config;
            _inventory = inventory;
            _catalog = catalog;
            Skills = skills;
        }

        internal void SaveCheckpoint()
        {
            _inventory.SaveCheckpoint();
            Skills.SaveCheckpoint();
        }

        internal void RestoreCheckpoint()
        {
            Stage = UpgradeStage.None;
            _inventory.RestoreCheckpoint();
            Skills.RestoreCheckpoint();
        }

        internal void Begin(int wave)
        {
            if (Stage != UpgradeStage.None) return;
            Skills.Roll(wave);
            PrepareStock(wave);
            Stage = UpgradeStage.Character;
        }

        internal void Advance()
        {
            Stage = Stage switch
            {
                UpgradeStage.Character => UpgradeStage.Weapons,
                UpgradeStage.Weapons => UpgradeStage.Shop,
                _ => UpgradeStage.None
            };
        }

        private void PrepareStock(int wave)
        {
            if (_stockWave == wave)
            {
                // A debug retry restores the same offers, not a free reroll.
                foreach (var offer in _offers) offer.Sold = false;
                return;
            }

            var pool = new List<WeaponConfig>();
            foreach (var config in _catalog.Weapons)
                if (config && config.Price > 0 && !pool.Contains(config)) pool.Add(config);

            var previous = _offers.Count > 0 ? _offers[0].Config : null;
            _offers.Clear();
            _stockWave = wave;
            if (pool.Count == 0) return;

            // Deal from shuffled sets so a small catalogue still has variety.
            for (int i = 0; i < _config.OfferCount; i++)
            {
                int start = i % pool.Count;
                int pick = _random.Next(start, pool.Count);
                if (i == 0 && pool.Count > 1 && pool[pick] == previous)
                    pick = (pick + 1) % pool.Count;
                (pool[start], pool[pick]) = (pool[pick], pool[start]);
                _offers.Add(new WeaponOffer(pool[start]));
            }
        }

        public bool TryLearn(int branch, int tier) =>
            Stage == UpgradeStage.Character && Skills.Learn(branch, tier);

        public bool TryUpgrade(Weapon item, int index)
        {
            if (Stage != UpgradeStage.Weapons || item == null || !item.CanUpgrade(index)) return false;
            int price = item.Config.Upgrades[index].Price;
            if (price <= 0 || !_progress.CanAfford(price) || !_inventory.TryUpgrade(item, index)) return false;
            return _progress.TrySpend(price);
        }

        public long SaleValue(Weapon item) =>
            (item.Config.Price + item.InvestedGold) * _config.ResalePercent / 100 +
            (long)(item.Level - 1) * _config.GoldPerWeaponLevel;

        public bool TrySell(Weapon item)
        {
            int slot = _inventory.IndexOf(item);
            if (Stage != UpgradeStage.Shop || Weapons.Count <= 1 || slot < 0) return false;
            long value = SaleValue(item);
            _inventory.Remove(slot);
            _progress.CreditSale(value);
            return true;
        }

        public bool TryBuy(WeaponOffer offer, Weapon replace = null)
        {
            if (Stage != UpgradeStage.Shop || offer == null || offer.Sold ||
                !_offers.Contains(offer) || offer.Price < 1) return false;

            int slot = replace == null ? Weapons.Count : _inventory.IndexOf(replace);
            if (slot < 0 || (replace == null && Full)) return false;

            long due = offer.Price - (replace == null ? 0L : SaleValue(replace));
            if (due > _progress.Gold) return false;

            _inventory.Equip(offer.Config, slot);
            offer.Sold = true;
            if (due > 0) _progress.TrySpend(due);
            else if (due < 0) _progress.CreditSale(-due);
            return true;
        }
    }
}
