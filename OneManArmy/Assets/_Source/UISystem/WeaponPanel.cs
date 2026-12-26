using System;
using System.Collections.Generic;
using UnityEngine;
using WeaponSystem;

namespace UISystem
{
    public sealed class WeaponPanel : RunPanel
    {
        [SerializeField] private ChoiceList _equipment;
        [SerializeField] private ChoiceList _upgrades;
        [SerializeField] private PanelAction _buy;

        private IReadOnlyList<Weapon> _weapons;
        private Action<Weapon, int> _upgrade;
        private int _slot;
        private int _choice;
        private long _gold;

        public void Bind(IReadOnlyList<Weapon> weapons, long gold, Action<Weapon, int> upgrade)
        {
            _weapons = weapons;
            _upgrade = upgrade;
            _gold = gold;
            _equipment.Bind(weapons.Count, SelectWeapon);
            SelectWeapon(0);
        }

        private void SelectWeapon(int index)
        {
            _slot = index;
            var item = _weapons[index];
            _choice = 0;
            for (int i = 0; i < item.Config.Upgrades.Length; i++)
            {
                if (item.Purchased(i)) continue;
                _choice = i;
                break;
            }
            _upgrades.Bind(item.Config.Upgrades.Length, SelectUpgrade);
            Refresh(_gold);
        }

        private void SelectUpgrade(int index)
        {
            _choice = index;
            Refresh(_gold);
        }

        public void Refresh(long gold)
        {
            _gold = gold;
            for (int i = 0; i < _weapons.Count; i++)
            {
                var w = _weapons[i];
                _equipment.Set(i, $"{i + 1}. {w.Config.DisplayName}",
                    $"Урон {w.Stats.Damage}     Интервал {w.Stats.Interval:0.##} с", $"Ур. {w.Level}", i == _slot);
            }

            var item = _weapons[_slot];
            var stats = item.Stats;
            var options = item.Config.Upgrades;
            string experience = item.RequiredExperience <= 0 ? "МАКС" : $"{item.Experience} / {item.RequiredExperience}";
            SetValues(gold.ToString(), $"{_slot + 1}. {item.Config.DisplayName}", item.Level.ToString(),
                experience, stats.Damage.ToString(), $"{stats.Interval:0.##} с", $"{stats.Range:0.##} м",
                item.Config.Type == AttackType.Melee ? $"Сектор  {stats.Arc:0.#} град." : $"Болт  {stats.ProjectileSpeed:0.#} м/с");

            for (int i = 0; i < options.Length; i++)
            {
                var option = options[i];
                bool owned = item.Purchased(i);
                string status = owned ? "Куплено" : $"{option.Price} зол.";
                var state = owned ? ChoiceState.Owned : item.CanUpgrade(i) && gold >= option.Price
                    ? ChoiceState.Ready : ChoiceState.Locked;
                _upgrades.Set(i, option.Title, $"{Effect(option)}    С ур. {option.Level}", status, i == _choice, state);
            }

            if (options.Length == 0)
            {
                _buy.Set("Нет улучшений", false, null);
                return;
            }
            var selected = options[_choice];
            string caption = item.Purchased(_choice) ? "Уже куплено" :
                item.Level < selected.Level ? $"Нужен уровень {selected.Level}" :
                gold < selected.Price ? "Не хватает золота" : $"Улучшить за {selected.Price} зол.";
            _buy.Set(caption, item.CanUpgrade(_choice) && gold >= selected.Price, Buy);
        }

        private void Buy() => _upgrade(_weapons[_slot], _choice);

        private static string Effect(WeaponUpgrade upgrade)
        {
            string amount = upgrade.Bonus.ToString("+0.##;-0.##;0");
            return upgrade.Stat switch
            {
                WeaponStat.Damage => $"Урон {amount}",
                WeaponStat.Interval => $"Интервал {amount} с",
                WeaponStat.Range => $"Дальность {amount} м",
                WeaponStat.Arc => $"Сектор {amount} град.",
                WeaponStat.ProjectileSpeed => $"Скорость {amount} м/с",
                _ => amount
            };
        }
    }
}
