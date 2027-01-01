using System;
using STL.Gameplay.Survival;
using STL.Gameplay.TimeWeather;
using UnityEngine;
using STL.Adapters.Unity.Time;

namespace STL.Adapters.Unity.Survival
{
    [DefaultExecutionOrder(-90)]
    public sealed class SurvivalRuntimeAdapter : MonoBehaviour
    {
        [SerializeField] private WorldClockRuntimeAdapter worldClock;
        [SerializeField, Min(0f)] private float hungerDrainPerSecond = 0.08f;
        [SerializeField, Min(0f)] private float starvationDamagePerSecond = 0.25f;
        [SerializeField, Min(0f)] private float nightExposureDamagePerSecond = 0.6944444f;
        [SerializeField, Min(0f)] private float restHealingPerSecond = 0.35f;
        [SerializeField, Min(1f)] private float restTimeMultiplier = 8f;

        private SurvivalVitals _vitals;
        private SurvivalRules _rules;
        private bool _isSheltered;
        private bool _isResting;

        public SurvivalVitals Vitals => _vitals;
        public bool IsSheltered => _isSheltered;
        public bool IsResting => _isResting;
        public bool IsAlive => _vitals != null && _vitals.IsAlive;
        public event Action<SurvivalStepResult> Stepped;
        public event Action Died;

        private void Awake()
        {
            if (worldClock == null)
            {
                Debug.LogError("[Survival] A WorldClockRuntimeAdapter reference is required.", this);
                enabled = false;
                return;
            }

            _vitals = new SurvivalVitals();
            _rules = new SurvivalRules(new SurvivalRates(
                hungerDrainPerSecond,
                starvationDamagePerSecond,
                nightExposureDamagePerSecond,
                restHealingPerSecond));
        }

        private void FixedUpdate()
        {
            if (_vitals == null || !_vitals.IsAlive) return;
            if (_isResting && (!_isSheltered || _vitals.Health >= _vitals.MaximumHealth))
                StopResting();

            WorldClockSnapshot clock = worldClock.Current;
            bool exposedToNight = clock.Phase == TimeOfDayPhase.Night && !_isSheltered;
            SurvivalStepResult result = _rules.Step(
                _vitals, UnityEngine.Time.fixedDeltaTime, exposedToNight, _isResting);
            Stepped?.Invoke(result);
            if (result.Died)
            {
                StopResting();
                Died?.Invoke();
            }
        }

        public bool TryBeginResting()
        {
            if (!_isSheltered || _isResting || _vitals == null || !_vitals.IsAlive
                || _vitals.Health >= _vitals.MaximumHealth) return false;
            _isResting = true;
            worldClock.SetTimeMultiplier(restTimeMultiplier);
            return true;
        }

        public void StopResting()
        {
            if (!_isResting) return;
            _isResting = false;
            if (worldClock != null) worldClock.SetTimeMultiplier(1.0);
        }

        public void SetSheltered(bool sheltered)
        {
            _isSheltered = sheltered;
            if (!sheltered) StopResting();
        }

        public double RestoreHunger(double amount) => _vitals == null ? 0.0 : _vitals.RestoreHunger(amount);

        private void OnDisable() => StopResting();

        private void OnValidate()
        {
            hungerDrainPerSecond = Mathf.Max(0f, hungerDrainPerSecond);
            starvationDamagePerSecond = Mathf.Max(0f, starvationDamagePerSecond);
            nightExposureDamagePerSecond = Mathf.Max(0f, nightExposureDamagePerSecond);
            restHealingPerSecond = Mathf.Max(0f, restHealingPerSecond);
            restTimeMultiplier = Mathf.Max(1f, restTimeMultiplier);
        }
    }
}
