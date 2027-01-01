using System;
using STL.Gameplay.TimeWeather;
using UnityEngine;

namespace STL.Adapters.Unity.Time
{
    [DefaultExecutionOrder(-100)]
    public sealed class WorldClockRuntimeAdapter : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float dayLengthSeconds = 240f;
        private WorldClock _clock;
        private double _timeMultiplier = 1.0;

        public WorldClockSnapshot Current { get; private set; }
        public event Action<TimeOfDayPhase, TimeOfDayPhase, long> PhaseChanged;
        public double TimeMultiplier => _timeMultiplier;

        private void Awake()
        {
            _clock = new WorldClock(dayLengthSeconds);
            Current = _clock.Advance(0.0);
        }

        private void FixedUpdate()
        {
            TimeOfDayPhase previousPhase = Current.Phase;
            Current = _clock.Advance(UnityEngine.Time.fixedDeltaTime, _timeMultiplier);
            if (Current.Phase != previousPhase)
                PhaseChanged?.Invoke(previousPhase, Current.Phase, Current.DayNumber);
        }

        public void SetTimeMultiplier(double multiplier)
        {
            if (double.IsNaN(multiplier) || double.IsInfinity(multiplier) || multiplier < 0.0)
                throw new ArgumentOutOfRangeException(nameof(multiplier));
            _timeMultiplier = multiplier;
        }

        private void OnValidate()
        {
            dayLengthSeconds = Mathf.Max(1f, dayLengthSeconds);
        }
    }
}
