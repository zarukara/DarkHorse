using System;
using UnityEngine;
using Random = System.Random;

namespace EnemySystem
{
    public sealed class ArcadeWaveSource : IWaveSource
    {
        private readonly ArcadeConfig _config;
        private readonly Random _random;
        private readonly DifficultyProfile[] _profiles;
        private readonly int[] _rotation;
        private readonly int _wavesPerProfile;
        private int _number;
        private int _remaining;
        private int _lastProfile = -1;
        private int _lastArchetype = -1;
        private readonly WaveArchetype _standard = new() { Name = "STANDARD" };

#if UNITY_EDITOR
        public int PreviewProfile { get; set; } = -1;
        public int PreviewArchetype { get; set; } = -1;
#endif

        public ArcadeWaveSource(ArcadeConfig config, int seed)
        {
            if (!config)
                throw new ArgumentNullException(nameof(config));

            _config = config;
            _profiles = config.Profiles.Count > 0
                ? config.Profiles.ToArray()
                : new[] { new DifficultyProfile { Name = "I" } };
            _random = new Random(seed);
            _rotation = new int[Mathf.Clamp(config.RotationSize, 1, _profiles.Length)];
            _wavesPerProfile = Mathf.Max(1, config.WavesPerProfile);
        }

        public WaveParameters Next()
        {
            int index = _number / _wavesPerProfile;
            if (index >= _profiles.Length)
                index = TakeRotatingProfile();
            _number++;
            int type = _config.UseArchetypes && _number > 1 ? ChooseArchetype() : -1;
#if UNITY_EDITOR
            if (PreviewProfile >= 0 && PreviewProfile < _profiles.Length)
                index = PreviewProfile;
            if (PreviewArchetype >= 0 && PreviewArchetype < _config.Archetypes.Count)
                type = PreviewArchetype;
            PreviewProfile = PreviewArchetype = -1;
#endif
            _lastProfile = index;
            _lastArchetype = type;
            WaveArchetype archetype = type < 0 ? _standard : _config.Archetypes[type];
            WaveModifiers variation = archetype.Modifiers;

            DifficultyProfile profile = _profiles[index];
            WaveModifiers mods = profile.Modifiers;
            int extra = (int)Math.Max(0L, _number - (long)_profiles.Length * _wavesPerProfile);
            int steps = _config.ScaleEndless ? extra / Mathf.Max(1, _config.WavesPerIncrease) : 0;
            float health = Scale(steps, _config.HealthIncrease, _config.MaxHealthScale);
            float damage = Scale(steps, _config.DamageIncrease, _config.MaxDamageScale);
            int duration = Roll(profile.Seconds, 5999);
            int count = Mathf.RoundToInt(Roll(profile.EnemyLimit, 500) * Limit(archetype.EnemyCount, 0.01f, 100f, 100f));
            float melee = Weight(mods.MeleeWeight * variation.MeleeWeight);
            float ranged = Weight(mods.RangedWeight * variation.RangedWeight);
            if (melee + ranged <= 0f)
            {
                melee = Weight(mods.MeleeWeight);
                ranged = Weight(mods.RangedWeight);
                if (melee + ranged <= 0f)
                    melee = ranged = 1f;
            }

            return new WaveParameters(_number, profile.Name, archetype.Name, duration,
                Mathf.Clamp(count, 1, Mathf.Clamp(_config.EnemyCap, 1, 500)),
                Limit(mods.SpawnRate * variation.SpawnRate, 0.01f, _config.SpawnRateCap, 5f),
                Limit(mods.Health * variation.Health * health, 0.01f, _config.HealthCap, 100f),
                Limit(mods.Damage * variation.Damage * damage, 0.01f, _config.DamageCap, 100f),
                Limit(mods.Speed * variation.Speed, 0.01f, _config.SpeedCap, 3f),
                Limit(mods.Gold * variation.Gold, 0f, 100f, 100f),
                Limit(mods.Experience * variation.Experience, 0f, 100f, 100f),
                melee, ranged);
        }

        private static float Weight(float value) => Limit(value, 0f, 100f, 100f);

        private int ChooseArchetype()
        {
            // Weighted reservoir sampling. Fall back to neutral if nothing else is available.
            int selected = -1;
            double total = 0;
            for (int i = 0; i < _config.Archetypes.Count; i++)
            {
                WaveArchetype item = _config.Archetypes[i];
                if (_lastArchetype == -1 && item.Name == _standard.Name)
                    continue;
                if (i == _lastArchetype || item.FirstWave > _number || item.Weight <= 0f || !float.IsFinite(item.Weight))
                    continue;

                total += item.Weight;
                if (_random.NextDouble() * total < item.Weight)
                    selected = i;
            }
            return selected;
        }

        private int Roll(Vector2Int range, int max)
        {
            int min = Mathf.Clamp(range.x, 1, max);
            return _random.Next(min, Mathf.Clamp(range.y, min, max) + 1);
        }

        private static float Scale(int steps, float increase, float cap) =>
            Mathf.Clamp(1f + steps * Mathf.Max(0f, increase), 1f, Mathf.Max(1f, cap));

        private static float Limit(float value, float min, float cap, float maximum)
        {
            float upper = float.IsNaN(cap) ? maximum : Mathf.Clamp(cap, min, maximum);
            return Mathf.Clamp(float.IsNaN(value) ? min : value, min, upper);
        }

        private int TakeRotatingProfile()
        {
            if (_remaining == 0)
            {
                int count = _rotation.Length;
                for (int i = 0; i < count; i++)
                {
                    int j = _random.Next(i + 1);
                    _rotation[i] = _rotation[j];
                    _rotation[j] = _profiles.Length - count + i;
                }

                // Draw from the end. Avoid repeats across the linear and shuffle boundaries.
                if (count > 1 && _rotation[count - 1] == _lastProfile)
                {
                    int other = _random.Next(count - 1);
                    (_rotation[count - 1], _rotation[other]) = (_rotation[other], _rotation[count - 1]);
                }
                _remaining = count;
            }
            return _rotation[--_remaining];
        }
    }
}
