namespace CombatSystem
{
    public interface IEnemyTargets
    {
        int Count { get; }
        Combatant this[int index] { get; }
    }
}
