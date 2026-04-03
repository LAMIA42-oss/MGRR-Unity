using System;
using UnityEngine;

namespace Aroboss.Motion_Warp {
    [CreateAssetMenu(fileName = "Warp Animation", menuName = "Motion Warping/Warp Animation")]
    public class WarpAnimationDataSO : RootMotionAnimationDataSO {
        [ReadOnly] public Vector3 totalRootMotionUntilWarpStartFrame;
        [ReadOnly] public Vector3 totalRootMotionBetweenWarpStartAndEndFrame;
        
        [Tooltip("The Frame in the Animation where the Warp should start")]
        public int startFrame;

        [Tooltip("The Frame in the Animation where the Warp should end")]
        public int endFrame;

        [Range(1, 100)]
        [Tooltip("By what percentage of the animation should the character be fully facing the target," +
                 "keep this value low. Rotation through the entire clip makes reaching the target inconsistent" +
                 " Value between 1 and 100")]
        public float rotationPercentage = 10f;
        
        [Range(0, 180)]
        [Tooltip("The maximum angle the character can warp to 0 -> 180 degrees")]
        public float maxAngleToTarget = 180f;
        
        [Tooltip("Keep Applying Rotation after the warp has ended. So from WarpEndFrame - Animation End Frame")]
        public bool keepApplyingRotationAfterWarpEnd = true;

        [Tooltip("The Distance from the point where we warp to to the actual target")]
        public float endDistanceToTarget = 1f;
        
        public override void PrecomputeRootMotion() {
            if(clip == null) {
                Debug.LogError("No clip assigned to warp animation");
                return;
            }
            if(targetObject == null) {
                Debug.LogError("No animator assigned to warped object");
                return;
            }
        
            // Compute total motion from 0 to startFrame and transform it to local space, because fuck rotation
            totalRootMotionUntilWarpStartFrame = targetObject.transform.
                InverseTransformDirection(CalculateMotionBetweenFrames(0, startFrame, clip.frameRate));

            // Compute total motion between startFrame and endFrame, because fuck rotation
            totalRootMotionBetweenWarpStartAndEndFrame = targetObject.transform.
                InverseTransformDirection(CalculateMotionBetweenFrames(startFrame, endFrame, clip.frameRate));
            
            base.PrecomputeRootMotion();
        }

        protected override FrameData[] CalculateFrameDatas() {
            if (clip == null || targetObject == null) {
                Debug.LogError("Clip oder TargetObject ist nicht zugewiesen");
                return Array.Empty<FrameData>();
            }

            var totalFrames = endFrame + 1 - startFrame;
            var result = new FrameData[totalFrames];
    
            for (var i = startFrame; i < endFrame + 1; i++) {
                var motionToEndFrame = targetObject.transform.
                    InverseTransformDirection(CalculateMotionBetweenFrames(i, endFrame, clip.frameRate));
                
                result[i - startFrame] = new FrameData {
                    frame = i,
                    distanceToEndFrame = motionToEndFrame,
                };
            }
    
            return result;
        }
        
        public Vector3 GetFrameMotionTillEndFromCurrentFrame(int currentFrame) {
            var currentWarpFrame = currentFrame - startFrame; 
            return frameDatas[currentWarpFrame].distanceToEndFrame;
        }
    }
}