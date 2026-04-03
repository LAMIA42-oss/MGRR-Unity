using System;
using UnityEngine;

namespace Aroboss.Motion_Warp {
    public class RootMotionAnimationDataSO : ScriptableObject {
        public AnimationClip clip;
        
        // Used to calculate the root motion
        [Tooltip("The Model that is Animated in the Clip. So the Character Mesh that you imported.")]
        public GameObject targetObject;
        
        [SerializeField] protected FrameData[] frameDatas;
        
        [ReadOnly] public Vector3 totalRootMotion;
        
        public virtual void PrecomputeRootMotion() {
            if(clip == null) {
                Debug.LogError("No clip assigned to warp animation");
                return;
            }
            if(targetObject == null) {
                Debug.LogError("No animator assigned to warped object");
                return;
            }

            int totalFrames = Mathf.FloorToInt(clip.length * clip.frameRate);
            // Compute total motion from 0 to the last frame, because fuck rotation
            totalRootMotion = targetObject.transform.
                InverseTransformDirection(CalculateMotionBetweenFrames(0, totalFrames - 1, clip.frameRate));

            frameDatas = CalculateFrameDatas();
        }
        
        // Helper method to compute motion between two frames
        protected Vector3 CalculateMotionBetweenFrames(int startFrame, int endFrame, float frameRate) {
            var totalMotion = Vector3.zero;
            for (var i = startFrame; i < endFrame; i++) {
                var startTime = i / frameRate;
                var endTime = (i + 1) / frameRate;
                var deltaPosition = GetRootMotionDeltaAtTime(startTime, endTime);
                totalMotion += deltaPosition;
            }
            
            return totalMotion;
        }
        protected Vector3 GetRootMotionDeltaAtTime(float startTime, float endTime) {
            var animated = targetObject.gameObject;
            var initialPosition = animated.transform.position;
            var initialRotation = animated.transform.rotation;
        
            // Logic for sampling animation
            clip.SampleAnimation(animated, startTime);
            var startPos = animated.transform.position;
            var startRot = animated.transform.rotation;
        
            clip.SampleAnimation(animated, endTime);
            var endPos = animated.transform.position;
        
            // Reset the position and rotation
            animated.transform.position = initialPosition;
            animated.transform.rotation = initialRotation;
        
            // Calculate the delta position considering rotation
            Vector3 deltaPosition = endPos - startPos;
            deltaPosition = startRot * deltaPosition;
        
            return deltaPosition;
        }
        
        protected virtual FrameData[] CalculateFrameDatas() {
            if (clip == null || targetObject == null) {
                Debug.LogError("Clip oder TargetObject ist nicht zugewiesen");
                return Array.Empty<FrameData>();
            }
            
            var startFrame = 0;
            var endFrame = Mathf.FloorToInt(clip.length * clip.frameRate);
            var totalFrames = endFrame;

            var result = new FrameData[totalFrames + 1];
    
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
        
        [Serializable]
        public class FrameData {
            [ReadOnly] public int frame; // Just visual for now.
            [ReadOnly] public Vector3 distanceToEndFrame;
        }
    }
}