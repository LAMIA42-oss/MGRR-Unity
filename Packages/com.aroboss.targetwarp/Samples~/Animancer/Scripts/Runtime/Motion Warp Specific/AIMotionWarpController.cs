#if ANIMANCER_INSTALLED
using System.Linq;
using Animancer;
using UnityEngine;

namespace Aroboss.Motion_Warp.Samples.Animancer {
    public class AIMotionWarpController : BaseMotionWarpController {
        [SerializeField] WarpAnimationDataSO[] warpAnimationDatas;
        [SerializeField] AnimationClip idleAnimationClip;
        
        const float NinetyPercent = 0.9f;
        AnimancerEvent _warpAnimationEndedEvent;
        AnimancerState _warpAnimationState;

        protected override void Start() {
            base.Start();

            _warpAnimationEndedEvent = new AnimancerEvent(NinetyPercent, DisableMotionWarp);
        }
        WarpAnimationDataSO ChooseRandomWarpAnimationData() {
            return warpAnimationDatas.ElementAt(Random.Range(0, warpAnimationDatas.Length));        
        }

        protected override bool IsInitialized() {
            return base.IsInitialized() && warpAnimationDatas.Length > 0;
        }
        
        public void TriggerWarp(Transform warpTarget) {
            if (_warpAnimationState is { IsPlaying: true }) { return; }
            
            // Dont Warp if we are already in a Warp or the state of the warp animation is currently playing
            if (MotionWarpingCalculator.IsInitialized()) { return; }

            var currentWarpAnimationData = ChooseRandomWarpAnimationData();
            
            // Warp possible?
            if (!MotionWarpingCalculator.IsWarpPossible(
                    warpTarget.position,
                    currentWarpAnimationData,
                    warpMaxRMMultiplier)) {
                return;
            }
            
            // Transition to the Warp Animation
            _warpAnimationState = animancerComponent.States.GetOrCreate(currentWarpAnimationData.clip);
            animancerComponent.Play(_warpAnimationState);
            
            // Setup WarpAnim-Ended Event
            _warpAnimationState.SharedEvents ??= new AnimancerEvent.Sequence { _warpAnimationEndedEvent };

            EnableMotionWarp(currentWarpAnimationData, warpTarget);
        }
        
        // Enable Motion Warp, remember to call the base method!
        // Simply going back to the exit state and nulling the DynamicWarpTarget
        protected override void DisableMotionWarp() {
            // Play Idle Animation
            animancerComponent.Play(idleAnimationClip);
            
            base.DisableMotionWarp();
        }
    }
}
#endif
