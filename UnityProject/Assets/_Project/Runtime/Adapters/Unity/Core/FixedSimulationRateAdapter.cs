using UnityEngine;

namespace STL.Adapters.Unity.Core
{
    /// <summary>Owns the global fixed-step settings for the lifetime of the active simulation composition.</summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class FixedSimulationRateAdapter : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float updatesPerSecond = 60f;
        [SerializeField, Range(1, 32)] private int maximumCatchUpSteps = 8;

        private float _previousFixedDeltaTime;
        private float _previousMaximumDeltaTime;
        private float _configuredFixedDeltaTime;
        private float _configuredMaximumDeltaTime;
        private bool _capturedPreviousSettings;
        private bool _settingsApplied;

        private void Awake()
        {
            _previousFixedDeltaTime = Time.fixedDeltaTime;
            _previousMaximumDeltaTime = Time.maximumDeltaTime;
            _capturedPreviousSettings = true;
        }

        private void OnEnable()
        {
            _configuredFixedDeltaTime = 1f / Mathf.Max(1f, updatesPerSecond);
            _configuredMaximumDeltaTime = _configuredFixedDeltaTime * Mathf.Max(1, maximumCatchUpSteps);
            Time.fixedDeltaTime = _configuredFixedDeltaTime;
            Time.maximumDeltaTime = _configuredMaximumDeltaTime;
            _settingsApplied = true;
        }

        private void OnDisable() => RestorePreviousSettings();

        private void OnDestroy() => RestorePreviousSettings();

        private void RestorePreviousSettings()
        {
            if (!_capturedPreviousSettings || !_settingsApplied) return;

            // Do not overwrite a deliberate change made by another runtime owner after our setup.
            if (Mathf.Approximately(Time.fixedDeltaTime, _configuredFixedDeltaTime))
                Time.fixedDeltaTime = _previousFixedDeltaTime;
            if (Mathf.Approximately(Time.maximumDeltaTime, _configuredMaximumDeltaTime))
                Time.maximumDeltaTime = _previousMaximumDeltaTime;

            _settingsApplied = false;
        }

        private void OnValidate()
        {
            updatesPerSecond = Mathf.Max(1f, updatesPerSecond);
            maximumCatchUpSteps = Mathf.Clamp(maximumCatchUpSteps, 1, 32);
        }
    }
}
