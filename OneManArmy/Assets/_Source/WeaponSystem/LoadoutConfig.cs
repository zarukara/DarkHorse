using UnityEngine;

namespace WeaponSystem
{
    [CreateAssetMenu(menuName = "Combat/Loadout")]
    public sealed class LoadoutConfig : ScriptableObject
    {
        [Min(1), Tooltip("Сколько слотов необходимо заполнить перед началом забега.")]
        public int StartingSlots = 1;

        [Tooltip("Оружие для выбора в меню. При прямом запуске CombatSandbox используется весь список.")]
        public WeaponConfig[] Weapons;
    }
}
