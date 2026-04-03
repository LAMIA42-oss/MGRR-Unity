using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Aroboss.Motion_Warp.Samples.Mecanim {
    [RequireComponent(typeof(Animator))]
    public class Enemy : MonoBehaviour {
        [Tooltip("The exact name of the Warp Animation State in the Animator")]
        [SerializeField] string pairedAnimationStateName = "Animation Pair Victim";
        [Tooltip("The empty animation clip that is inside of the paired animation state, so we can override it")]
        [SerializeField] AnimationClip emptyPairedAnimationClip;
        AnimatorOverrideController _animatorOverrideController;
        
        Animator _animator;
        
        void Awake() {
            _animator = GetComponent<Animator>();
        }

        void Start() {
            // Overwrite the Animator
            _animatorOverrideController = new AnimatorOverrideController(_animator.runtimeAnimatorController);
            _animator.runtimeAnimatorController = _animatorOverrideController;
        }

        public void TakeDamage() {
            if (_animator.GetCurrentAnimatorStateInfo(0).IsName(pairedAnimationStateName)) { return; }
            
            _animator.Play("Hit_F_1");
        }
        
        public void TriggerPairedAnimation(AnimationClip animationClip) {
            if (!ApplyAnimationOverride(animationClip)) {
                Debug.LogError("Animation Override failed! Check the Animation State name and the empty Animation Clip name.");
                return;
            }
            
            // Play the Animation
            _animator.Play(pairedAnimationStateName);
        }
        
        public void FaceTransform(Transform lookAtTransform, float yRotationOffset) {
            var targetPosition = lookAtTransform.position;
            var directionToTarget = targetPosition - transform.position;
            var baseRotation = Quaternion.LookRotation(directionToTarget);
            var yawOffset = Quaternion.Euler(0, yRotationOffset, 0);
            transform.rotation = baseRotation * yawOffset;
        }
        
        
        bool ApplyAnimationOverride(AnimationClip animationClip) {
            // Check for Inputs
            var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            _animatorOverrideController.GetOverrides(overrides);

            foreach (var overrideClip in overrides
                         .Where(overrideClip => overrideClip.Key.name == emptyPairedAnimationClip.name)) {
                _animatorOverrideController[overrideClip.Key] = animationClip;
                return true;
            }

            return false;
        }

        void OnAnimatorMove() {
            var deltaPosition = _animator.deltaPosition;
            deltaPosition.y = 0;
            transform.position += deltaPosition;
        }
    }
}
