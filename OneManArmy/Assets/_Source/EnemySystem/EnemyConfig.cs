using CombatSystem;
using UnityEngine;

namespace EnemySystem
{
    public enum EnemyType { Melee, Ranged }

    [CreateAssetMenu(menuName = "Combat/Enemy")]
    public sealed class EnemyConfig : ScriptableObject
    {
        public EnemyType Type;
        public Combatant Prefab;
        [Min(1)] public int Health = 40;
        [Min(0.1f)] public float Speed = 3f;
        [Min(1)] public int Damage = 10;
        [Min(0.01f)] public float Interval = 1f;
        [Min(0.1f)] public float AttackRange = 1.65f;
        [Header("Награда за убийство")]
        [Min(0)] public int Gold = 2;
        [Min(0)] public int Experience = 5;

        [Header("Ближний бой")]
        [Min(0f)] public float Windup = 0.2f;

        [Header("Стрелки · позиции и перемещение")]
        [Tooltip("Ориентир для выбора новой позиции. Точка остаётся на месте, когда игрок движется.")]
        [Min(0.1f)] public float PreferredDistance = 8f;
        [Tooltip("Разброс расстояний до новых позиций в обе стороны от предпочтительного.")]
        [Min(0f)] public float DistanceTolerance = 4f;
        [Tooltip("Через сколько секунд стрелок пересматривает маршрут, если ещё не дошёл до точки.")]
        [Min(0.5f)] public float RouteSeconds = 4f;
        [Tooltip("Желаемое расстояние между точками, выбранными разными стрелками.")]
        [Min(0f)] public float PositionSpacing = 5f;
        [Min(0.1f)] public float ProjectileSpeed = 8f;
    }
}
