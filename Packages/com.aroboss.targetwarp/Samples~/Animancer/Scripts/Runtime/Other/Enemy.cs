#if ANIMANCER_INSTALLED
using Animancer;
using UnityEngine;

namespace Aroboss.Motion_Warp.Samples.Animancer {
    [RequireComponent(typeof(AnimancerComponent))]
    public class Enemy : MonoBehaviour {
        [SerializeField] AnimationClip getHitAnimationClip;
        AnimancerState GetHitAnimationState => _animancerComponent.States.GetOrCreate(getHitAnimationClip);
        AnimancerState _pairedAnimationState;
        AnimancerComponent _animancerComponent;

        void Awake() {
            _animancerComponent = GetComponent<AnimancerComponent>();
        }

        void Start() {
            _animancerComponent.Animator.applyRootMotion = true;
        }

        public void TakeDamage() {
            // Don't play the animation if we are already playing it
            if(GetHitAnimationState is { IsPlaying: true, NormalizedTime: < .9f }) { return; }
            
            if (GetHitAnimationState.IsPlaying) {
                GetHitAnimationState.Time = 0; // Restart the animation
            }
            _animancerComponent.Play(GetHitAnimationState);
        }

        public void TriggerPairedAnimation(AnimationClip animationClip) {
            // Don't play the animation if we are already playing it
            if(_pairedAnimationState is { IsPlaying: true, NormalizedTime: < .9f }) { return; }
            
            _pairedAnimationState = _animancerComponent.States.GetOrCreate(animationClip);
            if (_pairedAnimationState.IsPlaying) {
                _pairedAnimationState.Time = 0; // Restart the animation
            }
            _animancerComponent.Play(_pairedAnimationState);
        }
        
        public void FaceTransform(Transform lookAtTransform, float yRotationOffset) {
            var targetPosition = lookAtTransform.position;
            var directionToTarget = targetPosition - transform.position;
            var baseRotation = Quaternion.LookRotation(directionToTarget);
            var yawOffset = Quaternion.Euler(0, yRotationOffset, 0);
            transform.rotation = baseRotation * yawOffset;
        }

        void OnAnimatorMove() {
            var deltaPosition = _animancerComponent.Animator.deltaPosition;
            deltaPosition.y = 0;
            transform.position += deltaPosition;
        }
    }
}
#endif
