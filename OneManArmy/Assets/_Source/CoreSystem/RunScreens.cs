using System;
using UISystem;
using UnityEngine;
using VContainer;
using WeaponSystem;

namespace CoreSystem
{
    [DisallowMultipleComponent]
    public sealed class RunScreens : MonoBehaviour
    {
        [SerializeField] private CharacterPanel _character;
        [SerializeField] private WeaponPanel _weapon;
        [SerializeField] private ShopPanel _shop;
        [SerializeField] private RunPanel _gameOver;

        private RunProgress _progress;
        private RunUpgrades _upgrades;
        private RunPanel _current;
        private int _wave, _branch, _tier, _slot, _offer;

        public event Action IntermissionFinished;
        public event Action<bool> MenuRequested;

        [Inject]
        public void Construct(RunProgress progress, RunUpgrades upgrades)
        {
            _progress = progress;
            _upgrades = upgrades;
            _progress.GoldChanged += OnGoldChanged;
        }

        private void OnDestroy()
        {
            if (_progress != null) _progress.GoldChanged -= OnGoldChanged;
        }

        private void OnGoldChanged(long gold)
        {
            if (_current == _weapon) _weapon.Refresh(gold);
            else if (_current == _shop) RefreshShop();
        }

        public void ShowCharacter(int wave)
        {
            _wave = wave;
            _branch = _tier = 0;
            Show(_character);
            var skills = _upgrades.Skills;
            for (int i = 0; i < skills.BranchCount; i++)
            {
                int branch = i;
                var path = skills.Branch(i);
                _character.SetHeading(i, path.Title);
                _character.Branch(i).Bind(path.Tiers.Length, tier => SelectSkill(branch, tier));
            }
            RefreshCharacter();
        }

        private void Show(RunPanel panel)
        {
            Hide();
            _current = panel;
            panel.Show(Advance, Array.Empty<string>());
        }

        private void Advance()
        {
            _upgrades.Advance();
            switch (_upgrades.Stage)
            {
                case UpgradeStage.Weapons:
                    Show(_weapon);
                    _weapon.Bind(_upgrades.Weapons, _progress.Gold, Upgrade);
                    break;
                case UpgradeStage.Shop:
                    Show(_shop);
                    _slot = _offer = 0;
                    RefreshShop();
                    break;
                case UpgradeStage.None:
                    Hide();
                    IntermissionFinished?.Invoke();
                    break;
            }
        }

        private void SelectSkill(int branch, int tier)
        {
            _branch = branch;
            _tier = tier;
            RefreshCharacter();
        }

        private void RefreshCharacter()
        {
            var skills = _upgrades.Skills;
            int points = _progress.SkillPoints;
            for (int b = 0; b < skills.BranchCount; b++)
            {
                var tiers = skills.Branch(b).Tiers;
                for (int t = 0; t < tiers.Length; t++)
                {
                    var skill = skills.Choice(b, t);
                    var state = skills.State(b, t);
                    bool learned = state == SkillState.Learned;
                    bool locked = state == SkillState.Locked;
                    string info = learned ? "Изучено" : locked ? "Заблокировано" :
                        points < skill.Cost ? "Не хватает очков" : "Доступно";
                    if (!learned && tiers[t].Choices.Length > 1) info += "   /   Сменный";
                    _character.Branch(b).Set(t, skill.Title, info, learned ? "" : $"{skill.Cost} очк.",
                        b == _branch && t == _tier, learned ? ChoiceState.Owned :
                        locked || points < skill.Cost ? ChoiceState.Locked : ChoiceState.Ready);
                }
            }

            var selected = skills.Choice(_branch, _tier);
            var status = skills.State(_branch, _tier);
            string experience = _progress.RequiredExperience == 0 ? "МАКС" :
                $"{_progress.Experience} / {_progress.RequiredExperience}";
            _character.SetValues($"Волна {_wave} завершена      Убийства {_progress.Kills}      Золото +{_progress.WaveGold}      Опыт +{_progress.WaveExperience}",
                _progress.Level.ToString(), experience, points.ToString(), skills.Health.ToString(),
                $"{skills.Speed:0.##} м/с", $"{skills.Acceleration:0.##} м/с<sup>2</sup>",
                $"{skills.AttractionRadius:0.##} м", skills.Capacity.ToString(), selected.Title, selected.Description.Replace("{amount}", selected.Amount.ToString("0.##")));

            string caption = status == SkillState.Learned ? "Уже изучено" :
                status == SkillState.Locked ? "Нужен предыдущий навык" :
                points < selected.Cost ? "Не хватает очков" : $"Изучить за {selected.Cost} очк.";
            _character.Learn.Set(caption, status == SkillState.Available && points >= selected.Cost, Learn);
        }

        private void Learn()
        {
            if (_upgrades.TryLearn(_branch, _tier)) RefreshCharacter();
        }

        private void Upgrade(Weapon item, int index)
        {
            _upgrades.TryUpgrade(item, index);
        }

        private void SelectSlot(int slot)
        {
            if (slot >= _upgrades.Weapons.Count) return;
            _slot = slot;
            RefreshShop();
        }

        private void SelectOffer(int index)
        {
            _offer = index;
            RefreshShop();
        }

        private void RefreshShop()
        {
            var items = _upgrades.Weapons;
            _slot = Math.Min(_slot, items.Count - 1);
            var offers = _upgrades.Offers;
            int capacity = _upgrades.Skills.Capacity;
            long gold = _progress.Gold;
            _shop.Equipment.Bind(Math.Max(capacity, items.Count), SelectSlot);
            for (int i = 0; i < Math.Max(capacity, items.Count); i++)
            {
                if (i >= items.Count)
                {
                    _shop.Equipment.Set(i, $"{i + 1}. Свободно", "Слот для покупки", "", false, ChoiceState.Locked);
                    continue;
                }
                var w = items[i];
                var s = w.Stats;
                _shop.Equipment.Set(i, $"{i + 1}. {w.Config.DisplayName}     Ур. {w.Level}",
                    ShopPanel.Stats(s.Damage, s.Interval, s.Range), $"{_upgrades.SaleValue(w)} зол.", i == _slot);
            }

            var item = items[_slot];
            long resale = _upgrades.SaleValue(item);
            _shop.Offers.Bind(offers.Count, SelectOffer);
            for (int i = 0; i < offers.Count; i++)
                _shop.ShowOffer(i, offers[i].Config, offers[i].Sold, i == _offer, gold >= offers[i].Price - resale);

            var selected = offers.Count > 0 ? offers[_offer] : null;
            long due = (selected?.Price ?? 0) - resale;
            bool available = selected != null && !selected.Sold;
            string exchange = due > 0 ? $"Доплата {due} зол." : due < 0 ? $"Возврат {-due} зол." : "Без доплаты";
            string detail = !available ? "Выберите доступный товар" :
                $"{_slot + 1}. {item.Config.DisplayName} на {selected.Config.DisplayName}\n{exchange}";
            _shop.SetValues(gold.ToString(), $"{items.Count} / {capacity}", detail);
            _shop.Sell.Set(items.Count > 1 ? $"Продать за {resale} зол." : "Последнее оружие", items.Count > 1, Sell);
            _shop.Buy.Set(!available ? "Нет в продаже" : _upgrades.Full ? "Нет места" :
                gold < selected.Price ? "Мало золота" : $"Купить за {selected.Price} зол.",
                available && !_upgrades.Full && gold >= selected.Price, Buy);
            _shop.Replace.Set(available && gold < due ? "Мало золота" : "Заменить выбранное",
                available && gold >= due, Replace);
        }

        private void Buy()
        {
            _upgrades.TryBuy(_upgrades.Offers[_offer]);
        }

        private void Sell()
        {
            long before = _progress.Gold;
            if (_upgrades.TrySell(_upgrades.Weapons[_slot]) && _progress.Gold == before) RefreshShop();
        }

        private void Replace()
        {
            long before = _progress.Gold;
            if (_upgrades.TryBuy(_upgrades.Offers[_offer], _upgrades.Weapons[_slot]) && _progress.Gold == before)
                RefreshShop();
        }

        public void ShowGameOver(int wave)
        {
            Hide();
            _current = _gameOver;
            _gameOver.Show(() => MenuRequested?.Invoke(true), new[]
            {
                wave.ToString(), _progress.TotalKills.ToString(),
                _progress.Level.ToString(), _progress.EarnedGold.ToString()
            }, () => MenuRequested?.Invoke(false));
        }

        public void Hide()
        {
            if (_current) _current.gameObject.SetActive(false);
            _current = null;
        }
    }
}
