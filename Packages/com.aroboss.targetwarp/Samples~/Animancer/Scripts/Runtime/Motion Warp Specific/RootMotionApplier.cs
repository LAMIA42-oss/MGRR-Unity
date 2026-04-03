#if ANIMANCER_INSTALLED
using UnityEngine;
using Animancer;

namespace Aroboss.Motion_Warp.Samples.Animancer {
    [RequireComponent(typeof(AnimancerComponent))]
    public class RootMotionApplier : MonoBehaviour {
        AnimancerComponent _animancerComponent;

        // The RootMotionWarpingCalculator that was created from our [ThirdPersonController]
        public RootMotionWarpingCalculator RootMotionWarpingCalculator { get; set; }
        void Awake() {
            _animancerComponent = GetComponent<AnimancerComponent>();
        }

        void OnAnimatorMove() {
            if (!IsInitialized()) { return; }
            if (!RootMotionWarpingCalculator.IsInitialized()) { return; }
        
            ApplyMovement();
            ApplyRotation();
        }

        // Apply Root Motion when outside of warp frames and apply Warped Motion when inside warp frames
        void ApplyMovement() {
            // Verify the Position and Rotation, is it correct?
            var stateInfo = _animancerComponent.States.Current;
            var currentFrame = GetCurrentFrame(stateInfo);
            
            transform.position = RootMotionWarpingCalculator.IsInWarpFrames(currentFrame)
                ? RootMotionWarpingCalculator.GetWarpedPositionTowardsTarget(_animancerComponent.Animator.deltaPosition, currentFrame)
                : transform.position + _animancerComponent.Animator.deltaPosition;
        }

        // Apply different rotation methods based on whether target is static or dynamic
        void ApplyRotation() {
            var currentFrame = GetCurrentFrame(_animancerComponent.States.Current);
            transform.rotation = RootMotionWarpingCalculator.GetRotationTowardsTarget(currentFrame, _animancerComponent.States.Current.NormalizedTime);
        }

        public void EnableRootMotion(bool state) {
            // Enable Root Motion
            _animancerComponent.Animator.applyRootMotion = state;
        }
        bool IsInitialized() {
            return RootMotionWarpingCalculator is not null 
                   && _animancerComponent is not null;

        }
        
        int GetCurrentFrame(AnimancerState currentState) {
            var currentClip = currentState.Clip;
            var totalFrames = Mathf.FloorToInt(currentClip.length * currentClip.frameRate);
            return Mathf.FloorToInt(currentState.NormalizedTime * totalFrames);
        }
    }
}
#endif
