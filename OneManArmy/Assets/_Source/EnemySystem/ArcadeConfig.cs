using System;
using System.Collections.Generic;
using UnityEngine;

namespace EnemySystem
{
    [Serializable]
    public sealed class WaveModifiers
    {
        [Min(0.01f)] public float SpawnRate = 1f;
        [Min(0.01f)] public float Health = 1f;
        [Min(0.01f)] public float Damage = 1f;
        [Min(0.01f)] public float Speed = 1f;
        [Min(0f)] public float Gold = 1f;
        [Min(0f)] public float Experience = 1f;
        [Min(0f)] public float MeleeWeight = 1f;
        [Min(0f)] public float RangedWeight = 1f;
    }

    [Serializable]
    public sealed class DifficultyProfile
    {
        public string Name = "New profile";
        public Vector2Int Seconds = new(60, 60);
        public Vector2Int EnemyLimit = new(150, 150);
        public WaveModifiers Modifiers = new();
    }

    [Serializable]
    public sealed class WaveArchetype
    {
        public string Name = "New archetype";
        [Min(0f)] public float Weight = 1f;
        [Min(1)] public int FirstWave = 2;
        [Min(0.01f)] public float EnemyCount = 1f;
        public WaveModifiers Modifiers = new();
    }

    [CreateAssetMenu(menuName = "Combat/Arcade balance")]
    public sealed class ArcadeConfig : ScriptableObject
    {
        [Min(1)] public int WavesPerProfile = 3;
        [Min(1)] public int RotationSize = 3;
        public List<DifficultyProfile> Profiles = new();

        public bool UseArchetypes = true;
        public List<WaveArchetype> Archetypes = new();

        [Header("Дополнительный рост после линейной части")]
        public bool ScaleEndless;
        [Min(1)] public int WavesPerIncrease = 5;
        [Min(0f)] public float HealthIncrease = 0.05f;
        [Min(0f)] public float DamageIncrease = 0.025f;
        [Min(1f)] public float MaxHealthScale = 1.5f;
        [Min(1f)] public float MaxDamageScale = 1.25f;

        [Header("Ограничения итоговых значений")]
        [Range(1, 500)] public int EnemyCap = 220;
        [Range(0.1f, 5f)] public float SpawnRateCap = 2.5f;
        [Range(0.1f, 3f)] public float SpeedCap = 1.25f;
        [Min(1f)] public float HealthCap = 5f;
        [Min(1f)] public float DamageCap = 3f;
    }
}
