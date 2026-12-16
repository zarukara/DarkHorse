using System.Collections.Generic;
using UnityEngine;

namespace EnemySystem
{
    public enum WaveEnding
    {
        [InspectorName("Сохранить конечный темп")] Continue,
        [InspectorName("Повторить с первой волны")] Repeat,
        [InspectorName("Остановить появление врагов")] Stop
    }

    [DisallowMultipleComponent]
    [AddComponentMenu("Combat/Порядок волн")]
    public sealed class WaveSchedule : MonoBehaviour
    {
        [Header("Аркадная волна")]
        [Tooltip("Общая длительность боя в секундах, включая паузу перед первой группой.")]
        [Min(1)] public int WaveDurationSeconds = 60;

        [Header("Этапы спавна идут сверху вниз по иерархии")]
        [Header("Ctrl+D на этапе — добавить копию")]
        [Header("Выключенные этапы пропускаются")]
        [Tooltip("Что делать, если расписание спавна закончилось раньше таймера волны.")]
        [SerializeField] private WaveEnding _afterLastWave;

        [Header("Лимит врагов и безопасная дистанция от игрока")]
        [Min(1)] public int MaxActive = 150;
        [Min(0f)] public float SafeDistance = 10f;

        [Header("Типы врагов · ближний бой и стрелки")]
        public EnemyConfig Melee;
        public EnemyConfig Ranged;

        [Header("Отступ от стен и разделение врагов")]
        [Tooltip("Расстояние от центра врага до внутреннего края стены.")]
        [Min(0.5f)] public float EdgeInset = 0.65f;
        [Tooltip("Желаемое расстояние между центрами соседних врагов.")]
        [Min(0.1f)] public float Separation = 0.95f;
        [Tooltip("Как быстро расходятся пересекающиеся враги, единиц в секунду.")]
        [Min(0f)] public float SeparationSpeed = 6f;

        private readonly List<EnemyWave> _waves = new();
        private int _index;
        private double _elapsed;
        private double _nextGroup;

        public void Restart()
        {
            _waves.Clear();
            if (isActiveAndEnabled)
            {
                for (int i = 0; i < transform.childCount; i++)
                {
                    if (transform.GetChild(i).TryGetComponent(out EnemyWave wave) && wave.isActiveAndEnabled)
                        _waves.Add(wave);
                }
            }

            _index = 0;
            _elapsed = _waves.Count > 0 ? -_waves[0].PauseBefore : 0f;
            _nextGroup = 0f;
        }

        public void Advance(float deltaTime) => _elapsed += deltaTime;

        public bool TryTakeGroup(out EnemyWave wave)
        {
            // Consume scheduled groups before crossing a boundary, preserving any overshoot.
            while (_index < _waves.Count)
            {
                wave = _waves[_index];
                float duration = Mathf.Max(1f, wave.Duration);
                bool keepGoing = _index == _waves.Count - 1 && _afterLastWave == WaveEnding.Continue;
                if (_nextGroup < duration || keepGoing)
                {
                    if (_elapsed < _nextGroup)
                        return false;

                    float interval = Mathf.Lerp(wave.StartInterval, wave.EndInterval, (float)(_nextGroup / duration));
                    _nextGroup += Mathf.Max(0.1f, interval);
                    return true;
                }

                if (_elapsed < duration)
                    return false;

                _index++;
                if (_index == _waves.Count && _afterLastWave == WaveEnding.Repeat)
                    _index = 0;
                if (_index < _waves.Count)
                {
                    _elapsed -= duration + _waves[_index].PauseBefore;
                    _nextGroup = 0f;
                }
            }

            wave = null;
            return false;
        }
    }
}
