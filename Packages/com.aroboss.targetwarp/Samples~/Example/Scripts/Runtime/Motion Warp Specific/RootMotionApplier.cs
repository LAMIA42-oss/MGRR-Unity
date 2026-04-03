using UnityEngine;

namespace Aroboss.Motion_Warp.Samples.Mecanim {
    [RequireComponent(typeof(Animator))]
    public class RootMotionApplier : MonoBehaviour {
        Animator _animator;

        // The RootMotionWarpingCalculator that was created from our [ThirdPersonController]
        public RootMotionWarpingCalculator RootMotionWarpingCalculator { get; set; }
        void Awake() {
            _animator = GetComponent<Animator>();
        }

        void Start() {
            _animator.applyRootMotion = true;
        }

        void OnAnimatorMove() {
            if (!IsInitialized()) { return; }
            if (!RootMotionWarpingCalculator.IsInitialized()) { return; }
        
            ApplyMovement();
            ApplyRotation();
        }

        // Apply Root Motion when outside of warp frames and apply Warped Motion when inside warp frames
        void ApplyMovement() {
            var stateInfo = _animator.GetCurrentAnimatorStateInfo(0);
            var currentFrame = GetCurrentFrame(stateInfo);
            
            transform.position = RootMotionWarpingCalculator.IsInWarpFrames(currentFrame)
                ? RootMotionWarpingCalculator.GetWarpedPositionTowardsTarget(_animator.deltaPosition, currentFrame)
                : transform.position + _animator.deltaPosition;
        }

        // Apply different rotation methods based on whether target is static or dynamic
        void ApplyRotation() {
            var stateInfo = _animator.GetCurrentAnimatorStateInfo(0);
            var currentFrame = GetCurrentFrame(stateInfo);
            var normalizedTime = stateInfo.normalizedTime;
            
            transform.rotation = RootMotionWarpingCalculator.GetRotationTowardsTarget(currentFrame, normalizedTime);
        }
        int GetCurrentFrame(AnimatorStateInfo stateInfo) {
            // Get current Animation
            var currentClip = RootMotionWarpingCalculator.CurrentAnimationClip;
            
            var frameRate = currentClip != null 
                ? currentClip.frameRate 
                // Fallback to 30 FPS if clip is null
                : 30f;
    
            // time in seconds
            var currentTimeInSeconds = stateInfo.normalizedTime * stateInfo.length;
    
            // Calculate the current frame
            return Mathf.FloorToInt(currentTimeInSeconds * frameRate);
        }
        bool IsInitialized() {
            return RootMotionWarpingCalculator is not null 
                   && _animator is not null;
        }
    }
}
