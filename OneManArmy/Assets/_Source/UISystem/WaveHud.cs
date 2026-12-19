using TMPro;
using UnityEngine;

namespace UISystem
{
    [DisallowMultipleComponent]
    public sealed class WaveHud : MonoBehaviour
    {
        [SerializeField] private TMP_Text _timer;
        [SerializeField] private TMP_Text _waveAndGold;
        [SerializeField] private TMP_Text _progress;
        [SerializeField] private GameObject _completionMessage;
        [SerializeField] private TMP_Text _summary;

        private int _displayedSeconds = -1;

        public void ResetView(int seconds)
        {
            _completionMessage.SetActive(false);
            SetTime(seconds);
        }

        public void SetTime(int seconds)
        {
            if (_displayedSeconds == seconds)
                return;

            _displayedSeconds = seconds;
            _timer.SetText("{0:00}:{1:00}", seconds / 60, seconds % 60);
        }

        public void SetGold(int wave, long gold)
        {
            if (gold < 10000000 && wave < 10000000)
                _waveAndGold.SetText("Волна {0}       Золото {1}", wave, gold);
            else
                _waveAndGold.text = $"Волна {wave}       Золото {gold}";
        }

        public void SetProgress(int level, int experience, int required, int points)
        {
            if (required == 0)
                _progress.SetText("Уровень {0}     Опыт МАКС     Очки {1}", level, points);
            else
                _progress.SetText("Уровень {0}     Опыт {1}/{2}     Очки {3}", level, experience, required, points);
        }

        public void ShowCompletion(int wave, int kills, long gold, long experience)
        {
            _summary.text = $"<size=125%>Волна {wave} завершена</size>\n\n" +
                $"Убито противников: {kills}\nПолучено золота: {gold}\nПолучено опыта: {experience}\n\n" +
                "Enter — следующая волна\nR — повторить волну\nEsc — главное меню";
            _completionMessage.SetActive(true);
        }

#if UNITY_EDITOR
        [SerializeField] private TMP_Text _debug;
        private string _debugFormat;
        private int _lastCount;

        public void SetDebugWave(string profile, string archetype, int limit)
        {
            _debugFormat = $"Профиль {profile}     {archetype}     Враги {{0}}/{limit}";
            _lastCount = -1;
            SetEnemyCount(0);
        }

        public void SetEnemyCount(int count)
        {
            if (_lastCount == count)
                return;

            _lastCount = count;
            _debug.SetText(_debugFormat, count);
        }
#endif
    }
}
