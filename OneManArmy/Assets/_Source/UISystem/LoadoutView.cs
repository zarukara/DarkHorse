using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WeaponSystem;

namespace UISystem
{
    [DisallowMultipleComponent]
    public sealed class LoadoutView : MonoBehaviour
    {
        [Serializable]
        private sealed class Choice
        {
            [SerializeField] private Button _button;
            [SerializeField] private TMP_Text _label;
            [SerializeField] private GameObject _highlight;

            public void Select() => _button.Select();

            public void Show(string label, bool selected)
            {
                _button.gameObject.SetActive(label != null);
                _label.text = label;
                _highlight.SetActive(selected);
            }
        }

        [SerializeField] private LoadoutConfig _config;

        [Header("Slots")]
        [SerializeField] private TMP_Text _slotTitle;
        [SerializeField] private TMP_Text _progress;
        [SerializeField] private Choice[] _slots;
        [SerializeField] private Button _previous;
        [SerializeField] private Button _next;

        [Header("Weapons")]
        [SerializeField] private Choice[] _weapons;
        [SerializeField] private TMP_Text _weaponName;
        [SerializeField] private TMP_Text _damage;
        [SerializeField] private TMP_Text _range;
        [SerializeField] private TMP_Text _interval;
        [SerializeField] private Button _start;

        private LoadoutSelection _selection;
        private int FirstVisibleSlot => _selection.ActiveSlot / _slots.Length * _slots.Length;

        private void OnEnable()
        {
            _selection = new LoadoutSelection(_config);
            Refresh();
        }

        private void OnDisable() => _selection = null;

        public void SelectSlot(int index)
        {
            _selection.SelectSlot(FirstVisibleSlot + index);
            Refresh();
        }

        public void ChangePage(int direction)
        {
            _selection.SelectSlot(FirstVisibleSlot + direction * _slots.Length);
            Refresh();
            _slots[0].Select();
        }

        public void ChooseWeapon(int index)
        {
            _selection.ChooseWeapon(index);
            Refresh();
        }

        public bool TryGetLoadout(out WeaponConfig[] weapons)
        {
            weapons = null;
            return _selection != null && _selection.TryGetLoadout(out weapons);
        }

        private void Refresh()
        {
            _slotTitle.text = _selection.ActiveSlot == 0 ? "Основной слот" : "Призрачный слот";
            _progress.text = $"Заполнено {_selection.FilledCount} из {_selection.SlotCount}";
            _start.interactable = _selection.IsComplete;
            bool paged = _selection.SlotCount > _slots.Length;
            _previous.gameObject.SetActive(paged);
            _next.gameObject.SetActive(paged);
            _previous.interactable = FirstVisibleSlot > 0;
            _next.interactable = FirstVisibleSlot + _slots.Length < _selection.SlotCount;

            for (int i = 0; i < _slots.Length; i++)
            {
                int slot = FirstVisibleSlot + i;
                string label = null;
                if (slot < _selection.SlotCount)
                {
                    var item = _selection.GetSlot(slot);
                    label = $"{slot + 1}. {(item ? item.DisplayName : "Пусто")}";
                }
                _slots[i].Show(label, slot == _selection.ActiveSlot);
            }

            var selected = _selection.SelectedWeapon;
            for (int i = 0; i < _weapons.Length; i++)
            {
                var item = i < _selection.OptionCount ? _selection.GetOption(i) : null;
                _weapons[i].Show(item ? item.DisplayName : null, item && item == selected);
            }

            _weaponName.text = selected ? selected.DisplayName : "Выберите оружие";
            _damage.text = selected ? selected.Damage.ToString() : "-";
            _range.text = selected ? $"{selected.Range:0.##} м" : "-";
            _interval.text = selected ? $"{selected.Interval:0.##} с" : "-";
        }
    }
}
