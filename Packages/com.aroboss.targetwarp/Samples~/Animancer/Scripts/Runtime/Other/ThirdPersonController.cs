#if ANIMANCER_INSTALLED
using Animancer;
using UnityEngine;
using Random = UnityEngine.Random;
#if INPUT_SYSTEM_INSTALLED
using UnityEngine.InputSystem;
#endif

namespace Aroboss.Motion_Warp.Samples.Animancer
{
    [RequireComponent(typeof(CharacterController))]
    public class ThirdPersonController : MonoBehaviour {
        [Header("Player")]
        [Tooltip("Move speed of the character in m/s")]
        public float MoveSpeed = 2.0f;

        [Tooltip("Sprint speed of the character in m/s")]
        public float SprintSpeed = 5.335f;

        [Tooltip("How fast the character turns to face movement direction")]
        [Range(0.0f, 0.3f)]
        public float RotationSmoothTime = 0.12f;

        [Tooltip("Acceleration and deceleration")]
        public float SpeedChangeRate = 10.0f;

        public AudioClip LandingAudioClip;
        public AudioClip[] FootstepAudioClips;
        [Range(0, 1)] public float FootstepAudioVolume = 0.5f;

        [Space(10)]
        [Tooltip("The height the player can jump")]
        public float JumpHeight = 1.2f;

        [Tooltip("The character uses its own gravity value. The engine default is -9.81f")]
        public float Gravity = -15.0f;

        [Space(10)]
        [Tooltip("Time required to pass before being able to jump again. Set to 0f to instantly jump again")]
        public float JumpTimeout = 0.50f;

        [Tooltip("Time required to pass before entering the fall state. Useful for walking down stairs")]
        public float FallTimeout = 0.15f;

        [Header("Player Grounded")]
        [Tooltip("If the character is grounded or not. Not part of the CharacterController built in grounded check")]
        public bool Grounded = true;
        
        [Tooltip("Useful for rough ground")]
        public float GroundedOffset = -0.14f;

        [Tooltip("The radius of the grounded check. Should match the radius of the CharacterController")]
        public float GroundedRadius = 0.28f;

        [Tooltip("What layers the character uses as ground")]
        public LayerMask GroundLayers;

        [Header("Animancer")]
        [SerializeField, Tooltip("The AnimancerComponent used to control animations for this character.")]
        AnimancerComponent AnimancerComponent;

        [Space(10)]
        [SerializeField, Tooltip("The transition asset for the locomotion animation.")]
        TransitionAssetBase locomotion;

        [SerializeField, Tooltip("The transition asset for the landing animation.")]
        TransitionAssetBase land;

        [SerializeField, Tooltip("The string asset used to control the movement speed parameter in the animation.")]
        StringAsset moveSpeed;

        [Space(10)]
        [SerializeField, Tooltip("The animation clip played when the character jumps.")]
        AnimationClip jumpAnimationClip;

        [SerializeField, Tooltip("The animation clip played when the character is in freefall.")]
        AnimationClip freefallAnimationClip;
        

        AnimancerState LandState => AnimancerComponent.States.GetOrCreate(land);
        AnimancerState JumpState => AnimancerComponent.States.GetOrCreate(jumpAnimationClip);
        AnimancerState FreefallState => AnimancerComponent.States.GetOrCreate(freefallAnimationClip);
        AnimancerState LocomotionState => AnimancerComponent.States.GetOrCreate(locomotion);
        bool AnimancerIsInitialized => AnimancerComponent != null && AnimancerComponent.IsGraphInitialized;

        AnimancerEvent _landEvent;

        // cinemachine
        private float _cinemachineTargetYaw;
        private float _cinemachineTargetPitch;

        // player
        private float _speed;
        private float _animationBlend;
        private float _targetRotation = 0.0f;
        private float _rotationVelocity;
        private float _verticalVelocity;
        private float _terminalVelocity = 53.0f;

        // timeout deltatime
        private float _jumpTimeoutDelta;
        private float _fallTimeoutDelta;
        
        // timeout grounded
        bool _wasGrounded;
        
        private CharacterController _controller;
        private GameObject _mainCamera;
        
        private void Awake() {
            // get a reference to our main camera
            if (_mainCamera == null)
            {
                _mainCamera = GameObject.FindGameObjectWithTag("MainCamera");
            }
            
            AnimancerComponent.InitializeGraph();
        }

        void OnEnable() {
            if (AnimancerIsInitialized) {
                AnimancerComponent.Play(LocomotionState, locomotion.FadeDuration);

                _landEvent = new AnimancerEvent(.9f, 
                    () => AnimancerComponent.Play(LocomotionState, locomotion.FadeDuration));
                LandState.SharedEvents = new AnimancerEvent.Sequence { _landEvent };
            }
        }
        
        private void Start()
        {
            _controller = GetComponent<CharacterController>();

            // reset our timeouts on start
            _jumpTimeoutDelta = JumpTimeout;
            _fallTimeoutDelta = FallTimeout;
        }
        void Update() {
            JumpAndGravity();
            GroundedCheck();
            Move();
        }

        private void GroundedCheck()
        {
            // set sphere position, with offset
            Vector3 spherePosition = new Vector3(transform.position.x, transform.position.y - GroundedOffset,
                transform.position.z);
            Grounded = Physics.CheckSphere(spherePosition, GroundedRadius, GroundLayers,
                QueryTriggerInteraction.Ignore);

            // Check if the character just landed
            if (Grounded && !_wasGrounded) {
                // Play the land animation
                if (AnimancerIsInitialized) {
                    AnimancerComponent.Play(LandState, land.FadeDuration);
                }
            }

            _wasGrounded = Grounded;
        }

        private void Move()
        {
#if INPUT_SYSTEM_INSTALLED
            var keyBoard = Keyboard.current;
            if (keyBoard == null)  {  return;  }
#endif
            // set target speed based on move speed, sprint speed and if sprint is pressed
            float targetSpeed =
#if INPUT_SYSTEM_INSTALLED
                keyBoard.leftShiftKey.isPressed
#else
                Input.GetKey(KeyCode.LeftShift)

#endif
                    ? SprintSpeed 
                    : MoveSpeed;
            
            // Calculate movement input from WASD keys
            Vector2 moveInput = Vector2.zero;
#if INPUT_SYSTEM_INSTALLED
            if (Keyboard.current != null && Keyboard.current.wKey.isPressed) moveInput.y += 1;
            if (Keyboard.current != null && Keyboard.current.sKey.isPressed) moveInput.y -= 1;
            if (Keyboard.current != null && Keyboard.current.aKey.isPressed) moveInput.x -= 1;
            if (Keyboard.current != null && Keyboard.current.dKey.isPressed) moveInput.x += 1;
#else
            if (Input.GetKey(KeyCode.W)) moveInput.y += 1;
            if (Input.GetKey(KeyCode.S)) moveInput.y -= 1;
            if (Input.GetKey(KeyCode.A)) moveInput.x -= 1;
            if (Input.GetKey(KeyCode.D)) moveInput.x += 1;
#endif
            
            // Normalize input if needed (to prevent faster diagonal movement)
            if (moveInput.magnitude > 1)
                moveInput.Normalize();
            
            // if there is no input, set the target speed to 0
            if (moveInput == Vector2.zero) targetSpeed = 0.0f;

            if (AnimancerIsInitialized) {
                AnimancerComponent.Parameters.SetValue(moveSpeed, _animationBlend);
            }
            
            // a reference to the players current horizontal velocity
            float currentHorizontalSpeed = new Vector3(_controller.velocity.x, 0.0f, _controller.velocity.z).magnitude;
            
            float speedOffset = 0.1f;
            float inputMagnitude = moveInput.magnitude; // We're using keyboard input, so no need for analogMovement check

            // accelerate or decelerate to target speed
            if (currentHorizontalSpeed < targetSpeed - speedOffset ||
                currentHorizontalSpeed > targetSpeed + speedOffset)
            {
                // creates curved result rather than a linear one giving a more organic speed change
                // note T in Lerp is clamped, so we don't need to clamp our speed
                _speed = Mathf.Lerp(currentHorizontalSpeed, targetSpeed * inputMagnitude,
                    Time.deltaTime * SpeedChangeRate);

                // round speed to 3 decimal places
                _speed = Mathf.Round(_speed * 1000f) / 1000f;
            }
            else
            {
                _speed = targetSpeed;
            }

            _animationBlend = Mathf.Lerp(_animationBlend, targetSpeed, Time.deltaTime * SpeedChangeRate);
            if (_animationBlend < 0.01f) _animationBlend = 0f;

            // normalise input direction
            Vector3 inputDirection = new Vector3(moveInput.x, 0.0f, moveInput.y).normalized;

            // if there is a move input rotate player when the player is moving
            if (moveInput != Vector2.zero)
            {
                _targetRotation = Mathf.Atan2(inputDirection.x, inputDirection.z) * Mathf.Rad2Deg +
                                  _mainCamera.transform.eulerAngles.y;
                float rotation = Mathf.SmoothDampAngle(transform.eulerAngles.y, _targetRotation, ref _rotationVelocity,
                    RotationSmoothTime);

                // rotate to face input direction relative to camera position
                transform.rotation = Quaternion.Euler(0.0f, rotation, 0.0f);
            }


            Vector3 targetDirection = Quaternion.Euler(0.0f, _targetRotation, 0.0f) * Vector3.forward;

            // move the player
            _controller.Move(targetDirection.normalized * (_speed * Time.deltaTime) +
                             new Vector3(0.0f, _verticalVelocity, 0.0f) * Time.deltaTime);
        }

        private void JumpAndGravity()
        {
            if (Grounded)
            {
                // reset the fall timeout timer
                _fallTimeoutDelta = FallTimeout;

                // stop our velocity dropping infinitely when grounded
                if (_verticalVelocity < 0.0f)
                {
                    _verticalVelocity = -2f;
                }

                // Jump
                if (
#if INPUT_SYSTEM_INSTALLED
                    Keyboard.current != null 
                        && Keyboard.current.spaceKey.wasPressedThisFrame
#else
                    Input.GetKeyDown(KeyCode.Space) 
#endif
                    && _jumpTimeoutDelta <= 0.0f)
                {
                    // the square root of H * -2 * G = how much velocity needed to reach desired height
                    _verticalVelocity = Mathf.Sqrt(JumpHeight * -2f * Gravity);

                    // update animator if using character
                    if (AnimancerIsInitialized) {
                        AnimancerComponent.Play(JumpState, .1f);
                    }
                }

                // jump timeout
                if (_jumpTimeoutDelta >= 0.0f)
                {
                    _jumpTimeoutDelta -= Time.deltaTime;
                }
            }
            else
            {
                // reset the jump timeout timer
                _jumpTimeoutDelta = JumpTimeout;

                // fall timeout
                if (_fallTimeoutDelta >= 0.0f)
                {
                    _fallTimeoutDelta -= Time.deltaTime;
                }
                else 
                {
                    if (!Grounded && _verticalVelocity < 0.0f) { // Are we really falling?)
                        // update animator if using character
                        if (AnimancerIsInitialized)
                        {
                            if (FreefallState is { IsPlaying: false }) {
                                AnimancerComponent.Play(FreefallState, .1f);
                            }
                        }
                    }
                }
            }

            // apply gravity over time if under terminal (multiply by delta time twice to linearly speed up over time)
            if (_verticalVelocity < _terminalVelocity)
            {
                _verticalVelocity += Gravity * Time.deltaTime;
            }
        }
        
        void OnDisable() {
            if (AnimancerIsInitialized) {
                LandState.SharedEvents.Remove(_landEvent);
            } 
        }

        private void OnDrawGizmosSelected()
        {
            Color transparentGreen = new Color(0.0f, 1.0f, 0.0f, 0.35f);
            Color transparentRed = new Color(1.0f, 0.0f, 0.0f, 0.35f);

            if (Grounded) Gizmos.color = transparentGreen;
            else Gizmos.color = transparentRed;

            // when selected, draw a gizmo in the position of, and matching radius of, the grounded collider
            Gizmos.DrawSphere(
                new Vector3(transform.position.x, transform.position.y - GroundedOffset, transform.position.z),
                GroundedRadius);
        }

        private void OnFootstep(AnimationEvent animationEvent)
        {
            if (animationEvent.animatorClipInfo.weight > 0.5f)
            {
                if (FootstepAudioClips.Length > 0)
                {
                    var index = Random.Range(0, FootstepAudioClips.Length);
                    AudioSource.PlayClipAtPoint(FootstepAudioClips[index], transform.TransformPoint(_controller.center), FootstepAudioVolume);
                }
            }
        }

        private void OnLand(AnimationEvent animationEvent)
        {
            if (animationEvent.animatorClipInfo.weight > 0.5f)
            {
                AudioSource.PlayClipAtPoint(LandingAudioClip, transform.TransformPoint(_controller.center), FootstepAudioVolume);
            }
        }
    }
}
#endif
