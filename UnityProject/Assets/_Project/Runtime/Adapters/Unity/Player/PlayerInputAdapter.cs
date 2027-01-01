using UnityEngine;
using UnityEngine.InputSystem;

namespace STL.Adapters.Unity.Player
{
    /// <summary>
    /// Single owner of player input actions. Samples the Input System during Dynamic Update;
    /// fixed-step consumers read the cached movement value while presentation consumes look deltas.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public sealed class PlayerInputAdapter : MonoBehaviour
    {
        private InputAction _move;
        private InputAction _mouseLook;
        private InputAction _gamepadLook;
        private InputAction _interact;
        private InputAction _eat;
        private InputAction _rest;
        private InputAction _lockCursor;
        private InputAction _unlockCursor;

        public Vector2 Move { get; private set; }
        public Vector2 MouseLook { get; private set; }
        public Vector2 GamepadLook { get; private set; }
        public bool InteractPressed { get; private set; }
        public bool EatPressed { get; private set; }
        public bool RestPressed { get; private set; }
        public bool LockCursorPressed { get; private set; }
        public bool UnlockCursorPressed { get; private set; }

        private void Awake()
        {
            _move = new InputAction("Move", InputActionType.Value);
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            _move.AddBinding("<Gamepad>/leftStick");
            _mouseLook = new InputAction("Mouse Look", InputActionType.Value, "<Mouse>/delta");
            _gamepadLook = new InputAction("Gamepad Look", InputActionType.Value, "<Gamepad>/rightStick");
            _interact = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
            _eat = new InputAction("Eat", InputActionType.Button, "<Keyboard>/f");
            _rest = new InputAction("Rest", InputActionType.Button, "<Keyboard>/z");
            _lockCursor = new InputAction("Lock Cursor", InputActionType.Button, "<Mouse>/leftButton");
            _unlockCursor = new InputAction("Unlock Cursor", InputActionType.Button, "<Keyboard>/escape");
        }

        private void OnEnable()
        {
            _move.Enable(); _mouseLook.Enable(); _gamepadLook.Enable();
            _interact.Enable(); _eat.Enable(); _rest.Enable();
            _lockCursor.Enable(); _unlockCursor.Enable();
        }

        private void Update()
        {
            Move = _move.ReadValue<Vector2>();
            MouseLook = _mouseLook.ReadValue<Vector2>();
            GamepadLook = _gamepadLook.ReadValue<Vector2>();
            InteractPressed = _interact.WasPressedThisFrame();
            EatPressed = _eat.WasPressedThisFrame();
            RestPressed = _rest.WasPressedThisFrame();
            LockCursorPressed = _lockCursor.WasPressedThisFrame();
            UnlockCursorPressed = _unlockCursor.WasPressedThisFrame();
        }

        private void OnDisable()
        {
            Move = Vector2.zero; MouseLook = Vector2.zero; GamepadLook = Vector2.zero;
            InteractPressed = EatPressed = RestPressed = LockCursorPressed = UnlockCursorPressed = false;
            _move?.Disable(); _mouseLook?.Disable(); _gamepadLook?.Disable();
            _interact?.Disable(); _eat?.Disable(); _rest?.Disable();
            _lockCursor?.Disable(); _unlockCursor?.Disable();
        }

        private void OnDestroy()
        {
            _move?.Dispose(); _mouseLook?.Dispose(); _gamepadLook?.Dispose();
            _interact?.Dispose(); _eat?.Dispose(); _rest?.Dispose();
            _lockCursor?.Dispose(); _unlockCursor?.Dispose();
        }
    }
}
