using UnityEngine;
using UnityEngine.InputSystem;

namespace STL.Adapters.Unity.Player
{
    [RequireComponent(typeof(Camera))]
    public sealed class ThirdPersonCameraAdapter : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField, Min(1f)] private float distance = 8.5f;
        [SerializeField, Min(0f)] private float focusHeight = 1.35f;
        [SerializeField] private float pitchRadians = 0.32f;
        [SerializeField] private float minimumPitchRadians = 0.12f;
        [SerializeField] private float maximumPitchRadians = 1.05f;
        [SerializeField, Min(0.0001f)] private float mouseSensitivity = 0.0025f;
        [SerializeField, Min(0.1f)] private float gamepadSensitivity = 2.2f;
        [SerializeField, Min(0.1f)] private float followSharpness = 10f;

        private InputAction _mouseLook;
        private InputAction _stickLook;
        private InputAction _lockCursor;
        private InputAction _unlockCursor;
        private float _yawRadians;
        private bool _cursorLocked;
        private bool _initialized;

        public double YawRadians => _yawRadians;

        private void Awake()
        {
            _mouseLook = new InputAction("Camera Mouse Look", InputActionType.Value, "<Mouse>/delta");
            _stickLook = new InputAction("Camera Stick Look", InputActionType.Value, "<Gamepad>/rightStick");
            _lockCursor = new InputAction("Lock Cursor", InputActionType.Button, "<Mouse>/leftButton");
            _unlockCursor = new InputAction("Unlock Cursor", InputActionType.Button, "<Keyboard>/escape");
            pitchRadians = Mathf.Clamp(pitchRadians, minimumPitchRadians, maximumPitchRadians);
        }

        private void OnEnable()
        {
            _mouseLook.Enable();
            _stickLook.Enable();
            _lockCursor.Enable();
            _unlockCursor.Enable();
        }

        private void Update()
        {
            if (_unlockCursor.WasPressedThisFrame()) SetCursorLocked(false);
            else if (_lockCursor.WasPressedThisFrame()) SetCursorLocked(true);

            if (!_cursorLocked) return;
            Vector2 mouseDelta = _mouseLook.ReadValue<Vector2>();
            Vector2 stickDelta = _stickLook.ReadValue<Vector2>();
            _yawRadians += mouseDelta.x * mouseSensitivity
                + stickDelta.x * gamepadSensitivity * Time.deltaTime;
            pitchRadians = Mathf.Clamp(pitchRadians - mouseDelta.y * mouseSensitivity
                - stickDelta.y * gamepadSensitivity * Time.deltaTime,
                minimumPitchRadians, maximumPitchRadians);
        }

        private void LateUpdate()
        {
            if (target == null) return;
            Vector3 focus = target.position + Vector3.up * focusHeight;
            float horizontalDistance = Mathf.Cos(pitchRadians) * distance;
            Vector3 desired = focus + new Vector3(
                Mathf.Sin(_yawRadians) * horizontalDistance,
                Mathf.Sin(pitchRadians) * distance,
                Mathf.Cos(_yawRadians) * horizontalDistance);

            if (!_initialized)
            {
                transform.position = desired;
                _initialized = true;
            }
            else
            {
                float blend = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
                transform.position = Vector3.Lerp(transform.position, desired, blend);
            }
            transform.LookAt(focus, Vector3.up);
        }

        public void SetTarget(Transform value)
        {
            target = value;
            _initialized = false;
        }

        public void SetCursorLocked(bool locked)
        {
            _cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void OnDisable()
        {
            _mouseLook.Disable();
            _stickLook.Disable();
            _lockCursor.Disable();
            _unlockCursor.Disable();
            SetCursorLocked(false);
        }

        private void OnDestroy()
        {
            _mouseLook?.Dispose();
            _stickLook?.Dispose();
            _lockCursor?.Dispose();
            _unlockCursor?.Dispose();
        }

        private void OnValidate()
        {
            distance = Mathf.Max(1f, distance);
            minimumPitchRadians = Mathf.Clamp(minimumPitchRadians, 0.01f, 1.4f);
            maximumPitchRadians = Mathf.Clamp(maximumPitchRadians, minimumPitchRadians + 0.01f, 1.55f);
            pitchRadians = Mathf.Clamp(pitchRadians, minimumPitchRadians, maximumPitchRadians);
        }
    }
}
