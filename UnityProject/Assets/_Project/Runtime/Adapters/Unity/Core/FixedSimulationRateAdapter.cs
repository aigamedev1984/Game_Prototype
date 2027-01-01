using UnityEngine;

namespace STL.Adapters.Unity.Core
{
    [DefaultExecutionOrder(-1000)]
    public sealed class FixedSimulationRateAdapter : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float updatesPerSecond = 60f;
        [SerializeField, Range(1, 32)] private int maximumCatchUpSteps = 8;

        private void Awake()
        {
            Time.fixedDeltaTime = 1f / Mathf.Max(1f, updatesPerSecond);
            Time.maximumDeltaTime = Time.fixedDeltaTime * Mathf.Max(1, maximumCatchUpSteps);
        }

        private void OnValidate()
        {
            updatesPerSecond = Mathf.Max(1f, updatesPerSecond);
            maximumCatchUpSteps = Mathf.Clamp(maximumCatchUpSteps, 1, 32);
        }
    }
}
