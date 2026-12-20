using System;

namespace CombatSystem
{
    public sealed class Health
    {
        public int Current { get; private set; }
        public int Maximum { get; private set; }
        public bool IsAlive => Current > 0;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public bool IsInvulnerable { get; set; }
#endif

        public event Action<int, int> HealthChanged;
        public event Action Died;
        internal event Action Damaged;

        public Health(int maximum) => Reset(maximum);

        public void Reset(int maximum)
        {
            if (maximum < 1)
                throw new ArgumentOutOfRangeException(nameof(maximum));

            Maximum = maximum;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            IsInvulnerable = false;
#endif
            SetCurrent(maximum);
        }

        public void Damage(int amount)
        {
            if (amount <= 0 || !IsAlive)
                return;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (IsInvulnerable)
                return;
#endif

            SetCurrent(Math.Max(0, Current - amount));
            Damaged?.Invoke();
            if (!IsAlive)
                Died?.Invoke();
        }

        public void Heal(int amount)
        {
            if (amount > 0 && IsAlive && Current < Maximum)
                SetCurrent(Current + Math.Min(amount, Maximum - Current));
        }

        private void SetCurrent(int value)
        {
            int previous = Current;
            Current = value;
            if (previous != value)
                HealthChanged?.Invoke(previous, value);
        }
    }
}
