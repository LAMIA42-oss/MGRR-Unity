using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Aroboss.Motion_Warp.Samples.Mecanim {
    public class AIMotionWarpController : BaseMotionWarpController {
        [SerializeField] WarpAnimationDataSO[] warpAnimationDatas;
        [SerializeField] string warpAnimationStateName = "Warp";
        [SerializeField] string exitStateName = "Idle";
        AnimatorOverrideController _animatorOverrideController;
        
        protected override void Start() {
            base.Start();
            
            // Override the Animator's 
            _animatorOverrideController = new AnimatorOverrideController(animator.runtimeAnimatorController);
            animator.runtimeAnimatorController = _animatorOverrideController;
        }

        WarpAnimationDataSO ChooseRandomWarpAnimationData() {
            return warpAnimationDatas.ElementAt(Random.Range(0, warpAnimationDatas.Length));        
        }

        /// <summary>Choose a random Warp Animation from the Array and Override the base state</summary>
        void OverrideWarpAnimationState(WarpAnimationDataSO warpAnimationDataSO) {
            var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            _animatorOverrideController.GetOverrides(overrides);

            foreach (var overrideClip in overrides
                         .Where(overrideClip 
                         => overrideClip.Key.name == emptyWarpAnimationClip.name)) {
                _animatorOverrideController[overrideClip.Key] = warpAnimationDataSO?.clip;
            }
        }

        protected override bool IsInitialized() {
            return base.IsInitialized() && warpAnimationDatas.Length > 0;
        }
        
        protected void Update() {
            if (!IsInitialized()) {
                Debug.LogError("Is Not initialized!");
                return;
            } // Are we initialized ourselves?
            
            // Exit Condition for the Warp Animation
            if (!MotionWarpingCalculator.IsInitialized()) { return; }
            
            var stateInfo = animator.GetCurrentAnimatorStateInfo(0);
            if (!stateInfo.IsName(warpAnimationStateName)) { return; } // Warp Animation is still playing
            if (stateInfo.normalizedTime < .90f) { return; }
            
            DisableMotionWarp();
        }
        
        public void TriggerWarp(Transform warpTarget) {
            // Dont Warp if we are already in a Warp or the state of the warp animation is currently playing
            if (MotionWarpingCalculator.IsInitialized() 
                || animator.GetCurrentAnimatorStateInfo(0).IsName(warpAnimationStateName)
                || animator.IsInTransition(0)) { return; }
            
            var currentWarpAnimationData = ChooseRandomWarpAnimationData();
            
            // Warp possible?
            if (!MotionWarpingCalculator.IsWarpPossible(
                    warpTarget.position,
                    currentWarpAnimationData,
                    warpMaxRMMultiplier)) {
                return;
            }
            
            OverrideWarpAnimationState(currentWarpAnimationData);
            animator.Play(warpAnimationStateName);
            
            EnableMotionWarp(currentWarpAnimationData, warpTarget);
        }
        
        // Enable Motion Warp, remember to call the base method!
        // Simply going back to the exit state and nulling the DynamicWarpTarget
        protected override void DisableMotionWarp() {
            animator.Play(exitStateName);
            
            base.DisableMotionWarp();
        }
    }
}