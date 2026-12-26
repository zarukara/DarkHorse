using System;
using UnityEngine;

namespace CoreSystem
{
    // One instance per combat scene. The checkpoint contains values, not shared asset state.
    public sealed class RunProgress
    {
        private struct Balance
        {
            public long Gold, EarnedGold, TotalKills;
            public int Level, Experience, SkillPoints;
        }

        private readonly ProgressionConfig _config;
        private Balance _current = new() { Level = 1 };
        private Balance _checkpoint;

        public long Gold => _current.Gold;
        public long EarnedGold => _current.EarnedGold;
        public long TotalKills => _current.TotalKills;
        public long WaveGold { get; private set; }
        public int Kills { get; private set; }

        public int Level => _current.Level;
        public int Experience => _current.Experience;
        public int RequiredExperience => _config.RequiredExperience(Level);
        public int SkillPoints => _current.SkillPoints;
        public long WaveExperience { get; private set; }

        public event Action<long> GoldChanged;
        public event Action<int, int> ExperienceChanged;
        public event Action<int> LeveledUp;

        public RunProgress(ProgressionConfig config) => _config = config;

        internal void SaveCheckpoint() => _checkpoint = _current;

        internal void RestoreCheckpoint()
        {
            var previous = _current;
            _current = _checkpoint;
            Kills = 0;
            WaveGold = 0;
            WaveExperience = 0;
            if (previous.Experience != Experience || previous.Level != Level || previous.SkillPoints != SkillPoints)
                ExperienceChanged?.Invoke(Experience, RequiredExperience);
            if (previous.Gold != Gold)
                GoldChanged?.Invoke(Gold);
        }

        internal void RecordKill()
        {
            Kills++;
            _current.TotalKills++;
        }

        public void AddExperience(int amount)
        {
            int required = RequiredExperience;
            if (amount <= 0 || required == 0)
                return;

            while (amount > 0 && required > 0)
            {
                int gain = Math.Min(amount, Math.Max(0, required - Experience));
                amount -= gain;
                WaveExperience += gain;
                _current.Experience += gain;
                if (Experience < required)
                    break;

                _current.Experience = 0;
                _current.Level++;
                _current.SkillPoints += Mathf.Clamp(_config.PointsPerLevel, 0, 1000);
                LeveledUp?.Invoke(Level);
                required = RequiredExperience;
            }
            ExperienceChanged?.Invoke(Experience, required);
        }

        public void AddGold(long amount)
        {
            if (amount <= 0 || Gold == long.MaxValue)
                return;

            long added = Math.Min(amount, long.MaxValue - Gold);
            _current.Gold += added;
            _current.EarnedGold += Math.Min(added, long.MaxValue - _current.EarnedGold);
            WaveGold += Math.Min(added, long.MaxValue - WaveGold);
            GoldChanged?.Invoke(Gold);
        }

        internal bool TrySpendPoints(int cost)
        {
            if (cost < 1 || SkillPoints < cost) return false;
            _current.SkillPoints -= cost;
            return true;
        }

        // Sale proceeds change the wallet, never the wave rewards or lifetime earnings.
        internal void CreditSale(long value)
        {
            if (value <= 0) return;
            _current.Gold += Math.Min(value, long.MaxValue - Gold);
            GoldChanged?.Invoke(Gold);
        }

        public bool CanAfford(long price) => price >= 0 && Gold >= price;

        public bool TrySpend(long price)
        {
            if (!CanAfford(price))
                return false;

            if (price > 0)
            {
                _current.Gold -= price;
                GoldChanged?.Invoke(Gold);
            }
            return true;
        }
    }
}
