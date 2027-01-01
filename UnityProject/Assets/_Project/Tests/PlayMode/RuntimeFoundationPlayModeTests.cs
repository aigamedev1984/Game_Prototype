using System.Collections;
using System.Reflection;
using NUnit.Framework;
using STL.Adapters.Unity.Survival;
using STL.Adapters.Unity.Time;
using UnityEngine;
using UnityEngine.TestTools;

namespace STL.Tests.PlayMode
{
    public sealed class RuntimeFoundationPlayModeTests
    {
        [UnityTest]
        public IEnumerator WorldClockAdvancesOnFixedSimulationTicks()
        {
            GameObject clockObject = new GameObject("Test World Clock");
            WorldClockRuntimeAdapter clock = clockObject.AddComponent<WorldClockRuntimeAdapter>();

            double initialSeconds = clock.Current.SecondsIntoDay;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.That(clock.Current.SecondsIntoDay, Is.GreaterThan(initialSeconds));
            Object.Destroy(clockObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SurvivalAdapterInitializesAgainstTheAuthoritativeClock()
        {
            GameObject clockObject = new GameObject("Test World Clock");
            WorldClockRuntimeAdapter clock = clockObject.AddComponent<WorldClockRuntimeAdapter>();

            GameObject survivalObject = new GameObject("Test Survival");
            survivalObject.SetActive(false);
            SurvivalRuntimeAdapter survival = survivalObject.AddComponent<SurvivalRuntimeAdapter>();
            FieldInfo clockField = typeof(SurvivalRuntimeAdapter).GetField(
                "worldClock", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(clockField, Is.Not.Null);
            clockField.SetValue(survival, clock);
            survivalObject.SetActive(true);

            yield return new WaitForFixedUpdate();

            Assert.That(survival.IsAlive, Is.True);
            Assert.That(survival.Vitals, Is.Not.Null);
            Assert.That(survival.IsResting, Is.False);

            Object.Destroy(survivalObject);
            Object.Destroy(clockObject);
            yield return null;
        }
    }
}
