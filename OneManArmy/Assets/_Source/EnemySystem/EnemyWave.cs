using UnityEngine;

namespace EnemySystem
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Combat/Волна")]
    public sealed class EnemyWave : MonoBehaviour
    {
        [Header("Пауза и длительность этапа спавна, сек")]
        [Tooltip("Сначала ждём столько секунд без новых врагов. Уже появившиеся продолжают сражаться.")]
        [Min(0f)] public float PauseBefore;
        [Tooltip("Сколько секунд действует этот этап спавна. Общая длительность боя задаётся в Arcade Balance Editor.")]
        [Min(1f)] public float Duration = 20f;

        [Header("Врагов в группе и доля стрелков, %")]
        [Tooltip("Сколько врагов появляется за один раз. Общий лимит задаётся в Arcade Balance Editor.")]
        [Min(1)] public int GroupSize = 2;
        [Tooltip("Базовая доля стрелков до применения весов профиля и архетипа.")]
        [Range(0, 100)] public int RangedPercent = 20;

        [Header("Интервал между группами, сек · меньше = чаще")]
        [Tooltip("Интервал в начале волны. Первая группа выходит сразу после паузы.")]
        [Min(0.1f)] public float StartInterval = 1.5f;
        [Tooltip("К этому интервалу плавно меняется темп. Одинаковые значения дают постоянный темп.")]
        [Min(0.1f)] public float EndInterval = 0.8f;
    }
}
