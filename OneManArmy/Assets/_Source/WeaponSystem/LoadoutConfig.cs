using UnityEngine;

namespace WeaponSystem
{
    [CreateAssetMenu(menuName = "Combat/Loadout")]
    public sealed class LoadoutConfig : ScriptableObject
    {
        public WeaponConfig[] Weapons;
    }
}
