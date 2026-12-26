using UnityEngine;

namespace CoreSystem
{
    public enum SkillEffect { Health, Speed, Acceleration, Attraction, Slots }

    [System.Serializable]
    public sealed class HeroSkill
    {
        public string Title;
        [TextArea, Tooltip("Подстановка {amount} показывает актуальную величину эффекта.")]
        public string Description;
        [Min(1)] public int Cost = 1;
        public SkillEffect Effect;
        [Min(0.01f)] public float Amount;
    }

    [System.Serializable]
    public sealed class SkillTier
    {
        [Tooltip("Один вариант задаёт постоянный узел. Несколько вариантов чередуются между волнами до покупки.")]
        public HeroSkill[] Choices;
    }

    [System.Serializable]
    public sealed class SkillBranch
    {
        public string Title;
        public SkillTier[] Tiers;
    }

    [CreateAssetMenu(menuName = "Combat/Run progression")]
    public sealed class ProgressionConfig : ScriptableObject
    {
        [Header("Опыт персонажа")]
        [Min(1)] public int FirstLevelExperience = 40;
        [Min(0)] public int ExperienceIncrease = 12;
        [Range(1, 10000)] public int MaxLevel = 100;
        [Range(0, 1000)] public int PointsPerLevel = 1;

        public int RequiredExperience(int level)
        {
            if (level >= Mathf.Clamp(MaxLevel, 1, 10000))
                return 0;

            long required = Mathf.Max(1, FirstLevelExperience) + (long)(level - 1) * Mathf.Max(0, ExperienceIncrease);
            return (int)System.Math.Min(required, int.MaxValue);
        }

        [Header("Ветки навыков")]
        public SkillBranch[] Branches;

        [Header("Оружейная лавка")]
        [Min(1)] public int InitialCapacity = 2;
        [Min(1)] public int OfferCount = 3;
        [Range(0, 100)] public int ResalePercent = 50;
        [Min(0)] public int GoldPerWeaponLevel = 2;

        [Header("Подбор золота")]
        public Transform CoinPrefab;
        [Min(0.1f)] public float AttractionRadius = 3.5f;
        [Min(0.05f)] public float PickupRadius = 0.55f;
        [Min(0.1f)] public float AttractionSpeed = 11f;
        [Min(0f)] public float Acceleration = 22f;
    }
}
