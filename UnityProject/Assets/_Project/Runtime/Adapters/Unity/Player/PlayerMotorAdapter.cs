using UnityEngine;
using UnityEngine.InputSystem;
using STL.Gameplay.Player;
using STL.Adapters.Unity.Survival;

namespace STL.Adapters.Unity.Player
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotorAdapter : MonoBehaviour
    {
        [SerializeField] private ThirdPersonCameraAdapter cameraRig;
        [SerializeField] private SurvivalRuntimeAdapter survival;
        [SerializeField, Min(0.1f)] private float walkSpeed = 8.5f;
        [SerializeField] private float gravity = -25f;
        [SerializeField, Min(0.1f)] private float turnSharpness = 12f;

        private CharacterController _controller;
        private InputAction _moveAction;
        private float _verticalVelocity;
        private Vector2 _moveInput;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _moveAction = new InputAction("Move", InputActionType.Value);
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            _moveAction.AddBinding("<Gamepad>/leftStick");
        }

        private void OnEnable() => _moveAction.Enable();
        private void OnDisable()
        {
            _moveInput = Vector2.zero;
            _moveAction.Disable();
        }

        // Input System defaults to Dynamic Update. Sample input here, then consume the
        // latest value in FixedUpdate so physics never reads an out-of-phase input event.
        private void Update()
        {
            _moveInput = _moveAction.ReadValue<Vector2>();
        }

        private void FixedUpdate()
        {
            Vector2 input = _moveInput;
            if (survival != null && (!survival.IsAlive || survival.IsResting)) input = Vector2.zero;
            double yaw = cameraRig != null ? cameraRig.YawRadians : 0.0;
            PlanarDirection direction = PlayerMovementRules.CalculateDirection(input.x, input.y, yaw);
            Vector3 horizontal = new Vector3((float)direction.East, 0f, (float)direction.North) * walkSpeed;

            if (_controller.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            else _verticalVelocity += gravity * Time.fixedDeltaTime;

            _controller.Move((horizontal + Vector3.up * _verticalVelocity) * Time.fixedDeltaTime);

            if (direction.IsMoving)
            {
                Quaternion desired = Quaternion.LookRotation(horizontal.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, desired,
                    1f - Mathf.Exp(-turnSharpness * Time.fixedDeltaTime));
            }
        }

        private void OnDestroy()
        {
            _moveAction?.Dispose();
            _moveAction = null;
        }
    }
}
