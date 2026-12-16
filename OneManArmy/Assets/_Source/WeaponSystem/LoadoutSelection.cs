using UnityEngine;

namespace WeaponSystem
{
    public sealed class LoadoutSelection
    {
        private readonly WeaponConfig[] _slots;
        private readonly WeaponConfig[] _options;

        public int SlotCount => _slots.Length;
        public int OptionCount => _options.Length;
        public int ActiveSlot { get; private set; }
        public int FilledCount { get; private set; }
        public bool IsComplete => FilledCount == SlotCount;
        public WeaponConfig SelectedWeapon => _slots[ActiveSlot];

        public LoadoutSelection(LoadoutConfig config)
        {
            _slots = new WeaponConfig[Mathf.Max(1, config.StartingSlots)];
            _options = config.Weapons;
        }

        public WeaponConfig GetSlot(int index) => _slots[index];
        public WeaponConfig GetOption(int index) => _options[index];

        public void SelectSlot(int index)
        {
            if (index >= 0 && index < SlotCount)
                ActiveSlot = index;
        }

        public void ChooseWeapon(int index)
        {
            if (index < 0 || index >= OptionCount || !_options[index])
                return;

            if (!SelectedWeapon)
                FilledCount++;

            _slots[ActiveSlot] = _options[index];
        }

        public bool TryGetLoadout(out WeaponConfig[] weapons)
        {
            weapons = IsComplete ? (WeaponConfig[])_slots.Clone() : null;
            return IsComplete;
        }
    }
}
