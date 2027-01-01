using System;

namespace STL.Gameplay.Survival
{
    public readonly struct SurvivalRates
    {
        public double HungerDrainPerSecond { get; }
        public double StarvationDamagePerSecond { get; }
        public double NightExposureDamagePerSecond { get; }
        public double RestHealingPerSecond { get; }

        public SurvivalRates(double hungerDrainPerSecond, double starvationDamagePerSecond,
            double nightExposureDamagePerSecond, double restHealingPerSecond)
        {
            ValidateRate(hungerDrainPerSecond, nameof(hungerDrainPerSecond));
            ValidateRate(starvationDamagePerSecond, nameof(starvationDamagePerSecond));
            ValidateRate(nightExposureDamagePerSecond, nameof(nightExposureDamagePerSecond));
            ValidateRate(restHealingPerSecond, nameof(restHealingPerSecond));
            HungerDrainPerSecond = hungerDrainPerSecond;
            StarvationDamagePerSecond = starvationDamagePerSecond;
            NightExposureDamagePerSecond = nightExposureDamagePerSecond;
            RestHealingPerSecond = restHealingPerSecond;
        }

        private static void ValidateRate(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0.0)
                throw new ArgumentOutOfRangeException(name, "Survival rates must be finite and non-negative.");
        }
    }

    public readonly struct SurvivalStepResult
    {
        public double HungerLost { get; }
        public double HealthLost { get; }
        public double HealthRestored { get; }
        public bool Died { get; }

        public SurvivalStepResult(double hungerLost, double healthLost, double healthRestored, bool died)
        {
            HungerLost = hungerLost; HealthLost = healthLost; HealthRestored = healthRestored; Died = died;
        }
    }

    /// <summary>Pure rule coordinator; does not know about shelters, input, UI, or Unity objects.</summary>
    public sealed class SurvivalRules
    {
        private readonly SurvivalRates _rates;
        public SurvivalRules(SurvivalRates rates) { _rates = rates; }

        public SurvivalStepResult Step(SurvivalVitals vitals, double elapsedSeconds,
            bool exposedToNight, bool resting)
        {
            if (vitals == null) throw new ArgumentNullException(nameof(vitals));
            if (double.IsNaN(elapsedSeconds) || double.IsInfinity(elapsedSeconds) || elapsedSeconds < 0.0)
                throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));
            if (!vitals.IsAlive || elapsedSeconds == 0.0)
                return new SurvivalStepResult(0, 0, 0, !vitals.IsAlive);

            double hungerLost = vitals.DrainHunger(_rates.HungerDrainPerSecond * elapsedSeconds);
            double starvationDamage = vitals.Hunger <= 0.0
                ? _rates.StarvationDamagePerSecond * elapsedSeconds : 0.0;
            double exposureDamage = exposedToNight ? _rates.NightExposureDamagePerSecond * elapsedSeconds : 0.0;
            double damage = vitals.ApplyDamage(starvationDamage + exposureDamage);
            double healing = resting ? vitals.RestoreHealth(_rates.RestHealingPerSecond * elapsedSeconds) : 0.0;
            return new SurvivalStepResult(hungerLost, damage, healing, !vitals.IsAlive);
        }
    }
}
