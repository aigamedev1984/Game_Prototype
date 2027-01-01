using System.Collections;
using System.Reflection;
using NUnit.Framework;
using STL.Adapters.Unity.Survival;
using STL.Adapters.Unity.Time;
using STL.Adapters.Unity.Player;
using STL.Adapters.Unity.Core;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine;
using UnityEngine.TestTools;

namespace STL.Tests.PlayMode
{
    public sealed class RuntimeFoundationPlayModeTests
    {
        [UnityTest]
        public IEnumerator FixedSimulationRateRestoresGlobalSettingsWhenDisabled()
        {
            float originalFixedDelta = Time.fixedDeltaTime;
            float originalMaximumDelta = Time.maximumDeltaTime;

            GameObject owner = new GameObject("Test Fixed Simulation Owner");
            owner.SetActive(false);
            FixedSimulationRateAdapter adapter = owner.AddComponent<FixedSimulationRateAdapter>();
            FieldInfo rateField = typeof(FixedSimulationRateAdapter).GetField(
                "updatesPerSecond", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(rateField, Is.Not.Null);
            rateField.SetValue(adapter, 120f);
            owner.SetActive(true);

            Assert.That(Time.fixedDeltaTime, Is.EqualTo(1f / 120f).Within(0.000001f));
            owner.SetActive(false);
            Assert.That(Time.fixedDeltaTime, Is.EqualTo(originalFixedDelta).Within(0.000001f));
            Assert.That(Time.maximumDeltaTime, Is.EqualTo(originalMaximumDelta).Within(0.000001f));

            Object.Destroy(owner);
            yield return null;
        }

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
        public IEnumerator PlayerMotorMovesForwardFromBufferedKeyboardInput()
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            GameObject player = new GameObject("Test Player");
            player.transform.position = new Vector3(0f, 0.05f, 0f);
            CharacterController controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.35f;
            controller.center = new Vector3(0f, 0.9f, 0f);

            PlayerInputAdapter input = player.AddComponent<PlayerInputAdapter>();
            PlayerMotorAdapter motor = player.AddComponent<PlayerMotorAdapter>();
            FieldInfo inputField = typeof(PlayerMotorAdapter).GetField(
                "playerInput", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(inputField, Is.Not.Null);
            inputField.SetValue(motor, input);

            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            yield return new WaitForSeconds(0.12f);

            Assert.That(player.transform.position.z, Is.LessThan(-0.2f));

            InputSystem.RemoveDevice(keyboard);
            Object.Destroy(player);
            Object.Destroy(ground);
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
