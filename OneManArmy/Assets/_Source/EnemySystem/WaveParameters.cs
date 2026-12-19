using UnityEngine;

namespace EnemySystem
{
    public interface IWaveSource
    {
        WaveParameters Next();
    }

    // One immutable roll per wave, reused unchanged on retry.
    public readonly struct WaveParameters
    {
        public readonly int Number, Duration, EnemyLimit;
        public readonly string Profile, Archetype;
        public readonly float SpawnRate, Health, Damage, Speed, Gold, Experience;
        public readonly float MeleeWeight, RangedWeight;

        public WaveParameters(int number, string profile, string archetype, int duration, int enemyLimit,
            float spawnRate, float health, float damage, float speed, float gold, float experience,
            float meleeWeight, float rangedWeight)
        {
            Number = number;
            Profile = profile;
            Archetype = archetype;
            Duration = duration;
            EnemyLimit = enemyLimit;
            SpawnRate = spawnRate;
            Health = health;
            Damage = damage;
            Speed = speed;
            Gold = gold;
            Experience = experience;
            MeleeWeight = meleeWeight;
            RangedWeight = rangedWeight;
        }

        public float RangedChance(int basePercent)
        {
            // Equal weights preserve each scheduled group's original composition.
            if (RangedWeight <= 0f) return 0f;
            if (MeleeWeight <= 0f) return 1f;
            float ranged = Mathf.Clamp(basePercent, 0, 100);
            float melee = (100f - ranged) * MeleeWeight;
            ranged *= RangedWeight;
            return ranged / (ranged + melee);
        }
    }

    internal readonly struct EnemyStats
    {
        public readonly int Health, Damage;
        public readonly float Speed;

        public EnemyStats(EnemyConfig config, WaveParameters wave)
        {
            Health = Mathf.Max(1, Mathf.RoundToInt(config.Health * wave.Health));
            Damage = Mathf.Max(1, Mathf.RoundToInt(config.Damage * wave.Damage));
            Speed = config.Speed * wave.Speed;
        }
    }
}
