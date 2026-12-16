using UnityEngine;

namespace WeaponSystem
{
    public enum AttackType { Melee, Ranged }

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
    }
}
