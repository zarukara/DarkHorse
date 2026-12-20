using System;
using UISystem;
using UnityEngine;
using VContainer;
using WeaponSystem;

namespace CoreSystem
{
    // The visible panel owns the only route forward. No combat state is changed here.
    [DisallowMultipleComponent]
    public sealed class RunScreens : MonoBehaviour
    {
        [SerializeField] private RunPanel _results;
        [SerializeField] private RunPanel _character;
        [SerializeField] private RunPanel _weapon;
        [SerializeField] private RunPanel _shop;
        [SerializeField] private RunPanel _gameOver;

        private RunProgress _progress;
        private WeaponInventory _inventory;
        private RunPanel _current;

        public event Action IntermissionFinished;
        public event Action<bool> MenuRequested;

        [Inject]
        public void Construct(RunProgress progress, WeaponInventory inventory)
        {
            _progress = progress;
            _inventory = inventory;
        }

        public void ShowResults(int wave)
        {
            Show(_results, ShowCharacter, wave.ToString(), _progress.Kills.ToString(),
                _progress.WaveGold.ToString(), _progress.WaveExperience.ToString(),
                _progress.Level.ToString(), _progress.SkillPoints.ToString());
        }

        private void ShowCharacter()
        {
            string experience = _progress.RequiredExperience == 0
                ? "МАКС"
                : $"{_progress.Experience} / {_progress.RequiredExperience}";
            Show(_character, ShowWeapon, _progress.Level.ToString(), experience,
                _progress.SkillPoints.ToString());
        }

        private void ShowWeapon()
        {
            var weapons = _inventory.Weapons;
            var names = new string[weapons.Count];
            for (int i = 0; i < weapons.Count; i++)
                names[i] = weapons[i].Config.DisplayName;

            Show(_weapon, ShowShop, names.Length == 0 ? "Нет" : string.Join(", ", names),
                _progress.Gold.ToString());
        }

        private void ShowShop() => Show(_shop, Finish, _progress.Gold.ToString());

        private void Finish()
        {
            Hide();
            IntermissionFinished?.Invoke();
        }

        private void Show(RunPanel panel, Action next, params string[] values)
        {
            Hide();
            _current = panel;
            panel.Show(next, values);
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
