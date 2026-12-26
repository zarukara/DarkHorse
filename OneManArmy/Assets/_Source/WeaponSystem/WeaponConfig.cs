using UnityEngine;

namespace WeaponSystem
{
    public enum AttackType { Melee, Ranged }

    public enum WeaponStat { Damage, Interval, Range, Arc, ProjectileSpeed }

    [System.Serializable]
    public sealed class WeaponUpgrade
    {
        public string Title;
        public WeaponStat Stat;
        public float Bonus;
        [Min(1)] public int Level = 1;
        [Min(1)] public int Price = 10;
    }

    [CreateAssetMenu(menuName = "Combat/Weapon")]
    public sealed class WeaponConfig : ScriptableObject
    {
        public string DisplayName;
        public AttackType Type;
        [Min(1)] public int Damage = 25;
        [Min(0.01f)] public float Interval = 0.7f;
        [Min(0.1f)] public float Range = 2.5f;
        [Range(1f, 360f)] public float Arc = 120f;
        [Min(0.1f)] public float ProjectileSpeed = 18f;
        public GameObject Model;

        [Header("Развитие экземпляра")]
        [Min(1)] public int Price = 35;
        [Min(1)] public int FirstLevelExperience = 30;
        [Min(0)] public int ExperienceIncrease = 20;
        [Min(1)] public int MaxLevel = 10;
        public WeaponUpgrade[] Upgrades = System.Array.Empty<WeaponUpgrade>();

        public int ExperienceFor(int level)
        {
            if (level >= MaxLevel) return 0;
            long amount = FirstLevelExperience + (long)(level - 1) * ExperienceIncrease;
            return (int)System.Math.Clamp(amount, 1L, int.MaxValue);
        }
    }
}
