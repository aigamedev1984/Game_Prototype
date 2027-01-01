using System;

namespace STL.Gameplay.Survival
{
    /// <summary>Mutable player survival state. Presentation and save serialization are owned elsewhere.</summary>
    public sealed class SurvivalVitals
    {
        public double MaximumHealth { get; }
        public double Health { get; private set; }
        public double Hunger { get; private set; }
        public bool IsAlive => Health > 0.0;

        public SurvivalVitals(double maximumHealth = 100.0, double initialHealth = 100.0, double initialHunger = 100.0)
        {
            if (!Finite(maximumHealth) || maximumHealth <= 0.0) throw new ArgumentOutOfRangeException(nameof(maximumHealth));
            MaximumHealth = maximumHealth;
            Health = Clamp(initialHealth, 0.0, maximumHealth);
            Hunger = Clamp(initialHunger, 0.0, 100.0);
        }

        public double RestoreHealth(double amount)
        {
            if (!Finite(amount) || amount <= 0.0 || !IsAlive) return 0.0;
            double before = Health;
            Health = Math.Min(MaximumHealth, Health + amount);
            return Health - before;
        }

        public double RestoreHunger(double amount)
        {
            if (!Finite(amount) || amount <= 0.0 || !IsAlive) return 0.0;
            double before = Hunger;
            Hunger = Math.Min(100.0, Hunger + amount);
            return Hunger - before;
        }

        internal double DrainHunger(double amount)
        {
            if (!Finite(amount) || amount <= 0.0 || !IsAlive) return 0.0;
            double before = Hunger;
            Hunger = Math.Max(0.0, Hunger - amount);
            return before - Hunger;
        }

        internal double ApplyDamage(double amount)
        {
            if (!Finite(amount) || amount <= 0.0 || !IsAlive) return 0.0;
            double before = Health;
            Health = Math.Max(0.0, Health - amount);
            return before - Health;
        }

        private static double Clamp(double value, double min, double max) =>
            !Finite(value) ? min : Math.Max(min, Math.Min(max, value));
        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
