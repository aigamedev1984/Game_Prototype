using UnityEngine;

namespace STL.Adapters.Unity.Core
{
    /// <summary>Sets the project's authoritative physics/simulation tick; no gameplay state is owned here.</summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class FixedSimulationRateAdapter : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float updatesPerSecond = 60f;
        [SerializeField, Min(0.05f)] private float maximumCatchUpSeconds = 0.25f;

        private void Awake()
        {
            Time.fixedDeltaTime = 1f / updatesPerSecond;
            Time.maximumDeltaTime = maximumCatchUpSeconds;
        }

        private void OnValidate()
        {
            updatesPerSecond = Mathf.Max(1f, updatesPerSecond);
            maximumCatchUpSeconds = Mathf.Max(0.05f, maximumCatchUpSeconds);
        }
    }
}
