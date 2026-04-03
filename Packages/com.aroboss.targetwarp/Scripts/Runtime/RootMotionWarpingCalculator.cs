using UnityEngine;
using Quaternion = UnityEngine.Quaternion;
using Vector3 = UnityEngine.Vector3;

namespace Aroboss.Motion_Warp {
    public class RootMotionWarpingCalculator  {
        // The current Warp Animation Data that is used for the warp
        WarpAnimationDataSO _warpAnimationDataSo;
        
        public AnimationClip CurrentAnimationClip => _warpAnimationDataSo?.clip;
        
        // Position where we start the Warp Animation (Not the Warp, but the exact position of starting before applying one bit of RM)
        Vector3 _startPosition;
        
        Quaternion _startRotation;

        // Target point where the Warp Animation should go to
        Transform _warpTarget;

        // GameObject with the Animator Component on (Your Character Mesh Probably)
        readonly Transform _animatedGameObject;
        
        // The Target you Apply Rotation for your Character on, so the one with the RigidBody/ CharacterController on it.
        readonly Transform _rotationTarget;

        /// <param name="animatedGameObject">The GameObject where the Animator for the RootMotion Animation</param>
        /// <param name="rotationTarget">The GameObject that controls character rotation</param>
        public RootMotionWarpingCalculator(Transform animatedGameObject, Transform rotationTarget) {
            _animatedGameObject = animatedGameObject;
            _rotationTarget = rotationTarget;
        }
        
        /// <summary>Call to prepare for Motion Warp</summary>
        /// <param name="newWarpTarget">Target for the Motion Warp</param>
        /// <param name="newWarpAnimationDataSo">The Data Object of the Motion Warp you are trying to perform</param>
        /// <param name="startPosition">The Position of your Character that tries the Motion Warp. So the Position of the GameObject with the CharacterController/ Rigidbody on it.</param>
        public void SetWarpAnimationAndTarget(Transform newWarpTarget, WarpAnimationDataSO newWarpAnimationDataSo, Vector3 startPosition) {
            _warpAnimationDataSo = newWarpAnimationDataSo;
            _warpTarget = newWarpTarget;
            _startPosition = startPosition;
            _startRotation = _rotationTarget.rotation;
        }
        
        /// <summary> Call after the Motion Warp was performed.</summary>
        public void NullAllConditions() {
            _warpTarget = null;
            _warpAnimationDataSo = null;
        }

        #region Calculus

        /// <summary>
        /// Calculates rotation that gradually aligns with the target's forward direction (flattened to XZ plane)
        /// based on animation progress and the configured rotation percentage setting.
        /// 
        /// Usecase: Dynamic Targets when using the Target.cs
        /// </summary>
        /// <param name="currentFrame">The Current Frame of the Animation that you are in</param>
        /// <param name="normalizedTime">The Normalized Time of the Animation that you are in - How far are we in the Animation?</param>
        /// <returns>
        /// If animation progress exceeds the configured percentage: the target rotation directly.
        /// Otherwise: a rotation quaternion blended between current and target rotation based on animation progress.
        /// </returns>
        public Quaternion GetRotationToTargetForward(int currentFrame, float normalizedTime) {
            if (_warpTarget == null || _animatedGameObject == null) { return _startRotation; }
    
            // Dont rotate if we are after warp frames and dont want to keep applying rotation
            if (!_warpAnimationDataSo.keepApplyingRotationAfterWarpEnd && IsAfterWarpFrames(currentFrame)) {
                return _startRotation;
            }

            // --- Calculation Target Rotation ---
            // Get the target's forward direction, but flatten it to the XZ plane
            var targetForward = _warpTarget.forward;
            var flatDirection = new Vector3(targetForward.x, 0f, targetForward.z).normalized;

            // Null-Vector check
            var targetRotation = flatDirection.sqrMagnitude < Mathf.Epsilon 
                ? _startRotation // No rotation difference, keep start rotation
                : Quaternion.LookRotation(flatDirection);

            // Clamp between 1 and 100, since we are about to divide by 100
            var fullRotationPercentage = Mathf.Clamp(_warpAnimationDataSo.rotationPercentage, 1f, 100f);

            // Normalized Time, when should the rotation be done?
            var targetNormalizedTime = fullRotationPercentage / 100f;

            // Fallback to <see cref="_startRotation"/> if targetNormalizedTime is zero
            if (targetNormalizedTime <= Mathf.Epsilon) { return _startRotation; }

            // Calculating the interpolation factor
            // Linear scaling from 0 to 1, while normalizedTime goes from 0 to targetNormalizedTime.
            // Handles if we overstep the targetNormalizedTime, the interpolationFactor will be clamped to 1, so we fully face the target.
            var interpolationFactor = Mathf.Clamp01(normalizedTime / targetNormalizedTime);

            // Interpolate between the start rotation and the target rotation
            return Quaternion.Slerp(_startRotation, targetRotation, interpolationFactor);
        }

        /// <summary>
        /// Calculates rotation that gradually faces towards the target position (with offset) based on animation progress 
        /// and the configured rotation percentage setting. The rotation is flattened to the XZ plane.
        /// </summary>
        /// <param name="currentFrame">The Current Frame of the Animation that you are in</param>
        /// <param name="normalizedTime">The Normalized Time of the Animation that you are in - How far are we in the Animation?</param>
        /// <returns>
        /// If animation progress exceeds the configured percentage: the target rotation directly.
        /// Otherwise: a rotation quaternion blended between current and target rotation based on animation progress.
        /// </returns>
        public Quaternion GetRotationTowardsTarget(int currentFrame, float normalizedTime) {
            if (_warpTarget == null || _animatedGameObject == null) { return _startRotation; }
            
            // Dont rotate if we are after warp frames and dont want to keep applying rotation
            if (!_warpAnimationDataSo.keepApplyingRotationAfterWarpEnd && IsAfterWarpFrames(currentFrame)) {
                return _rotationTarget.rotation;
            }

            // --- Calculation Target Rotation ---
            var targetPos = _warpTarget.position;
            var currentPos = _animatedGameObject.position;
            
            // Calculate the direction to the target position
            Vector3 directionToTarget = (targetPos - currentPos).normalized;

            // Target Rotation based on xz plane
            var flatDirection = new Vector3(directionToTarget.x, 0f, directionToTarget.z).normalized;

            // Null-Vector check
            var targetRotation = flatDirection.sqrMagnitude < Mathf.Epsilon 
                ? _startRotation // No rotation difference, keep start rotation
                : Quaternion.LookRotation(flatDirection);

            // Clamp between 1 and 100, since we are about to divide by 100
            var fullRotationPercentage = Mathf.Clamp(_warpAnimationDataSo.rotationPercentage, 1f, 100f);

            // Normalized Time, when should the rotation be done?
            var targetNormalizedTime = fullRotationPercentage / 100f;

            // Fallback to start rotation if targetNormalizedTime is zero
            if (targetNormalizedTime <= Mathf.Epsilon) { return _startRotation; }

            // Calculating the interpolation factor
            // Linear scaling from 0 to 1, while normalizedTime goes from 0 to targetNormalizedTime.
            // Handles if we overstep the targetNormalizedTime, the interpolationFactor will be clamped to 1, so we fully face the target.
            var interpolationFactor = Mathf.Clamp01(normalizedTime / targetNormalizedTime);

            // Interpolate between the start rotation and the target rotation
            return Quaternion.Slerp(_startRotation, targetRotation, interpolationFactor);
        }
        
        /// <summary>
        /// Calculates the warped position that guides the character toward the target position during motion warping.
        /// Dynamically adjusts movement speed and direction based on remaining distance and animation progress.
        /// </summary>
        /// <param name="deltaPosition">The current frame's root motion delta position</param>
        /// <param name="currentFrame">Current Frame of the Animation</param>
        /// <returns>
        /// A warped position that moves the character toward the target, so by the warp end you reach the target position.
        /// Y position is always matched with the target's Y position (No influence)
        /// </returns>
        public Vector3 GetWarpedPositionTowardsTarget(Vector3 deltaPosition, int currentFrame) {
            var currentPosition = _animatedGameObject.position;
            var directionToTarget = (_warpTarget.position - currentPosition).normalized;
            var distanceToTarget = Vector3.Distance(currentPosition, _warpTarget.position);

            // Ensure the offset never exceeds the current distance to the target, preventing overshoot
            var appliedOffset = Mathf.Min(_warpAnimationDataSo.endDistanceToTarget, distanceToTarget);
            
            // Target position with applied offset
            var targetPositionWithOffset = _warpTarget.position - directionToTarget * appliedOffset;
            
            // Calculate the remaining distance to the target position with offset
            var remainingDistanceToTargetWithOffset = Vector3.Distance(
                new Vector3(currentPosition.x, 0, currentPosition.z), 
                new Vector3(targetPositionWithOffset.x, 0, targetPositionWithOffset.z));
            
            
            // We are in our last frame, so we can just set the position to the target position
            // TODO: Could get a bit improved, because OnAnimatorMove is called multiple times in the last frame - So it could be done more gently
            if (currentFrame >= _warpAnimationDataSo.endFrame) {
                return targetPositionWithOffset;
            }
            
            // Adjust the scaleFactor based on remaining distance and remaining animation motion
            var frameMotionTillWarpEnd = Mathf.Abs(_warpAnimationDataSo.GetFrameMotionTillEndFromCurrentFrame(currentFrame).z);
            var scaleFactor = remainingDistanceToTargetWithOffset / frameMotionTillWarpEnd;

            // Motion for this one frame
            var frameMotion = deltaPosition * scaleFactor;
            
            // If frameMotion is Nan, set it to zero
            if (float.IsNaN(frameMotion.x)) {
                frameMotion.x = 0f;
            }
            if (float.IsNaN(frameMotion.z)) {
                frameMotion.z = 0f;
            }
            if(float.IsNaN(frameMotion.y)) {
                frameMotion.y = 0f;
            }

            // Transform the frame motion to local space
            var localFrameMotion = _animatedGameObject.InverseTransformDirection(frameMotion);
            // Ensure the local position is within bounds
            localFrameMotion.x = Mathf.Clamp(localFrameMotion.x, -1f, 1f);
            localFrameMotion.z = Mathf.Clamp(localFrameMotion.z, 0f, remainingDistanceToTargetWithOffset);
            // Transform back to world space
            frameMotion = _animatedGameObject.TransformDirection(localFrameMotion);
            
            // Adjust the position based on the direction to the target
            var newPosition = _animatedGameObject.position + directionToTarget * frameMotion.magnitude;
            
            {
                var remainingYDistance = _warpTarget.position.y - currentPosition.y;
                var remainingFrames = _warpAnimationDataSo.endFrame - currentFrame;

                var yMovementPerFrame = remainingYDistance / remainingFrames;
                var calculatedY = currentPosition.y + yMovementPerFrame;

                newPosition.y = calculatedY; 
            }
            
            
            return newPosition;
        }
        
        #endregion
        
        #region Warp Checks
        
        /// <summary>
        /// Determines if a motion warp to the specified target position is possible based on multiple criteria.
        /// </summary>
        /// <remarks>
        /// The method performs three validation checks:
        /// <list type="number">
        ///   <item>
        ///     <description>Minimum distance check: Ensures the character is far enough from the target 
        ///     that it won't overshoot before the warp animation begins</description>
        ///   </item>
        ///   <item>
        ///     <description>Maximum distance check: Verifies the target is within reach based on the 
        ///     animation's root motion multiplied by the provided multiplier</description>
        ///   </item>
        ///   <item>
        ///     <description>Angle check: Confirms the character doesn't need to rotate beyond the 
        ///     specified maximum angle to face the target</description>
        ///   </item>
        /// </list>
        /// </remarks>
        /// <param name="warpTargetPosition">The world position to warp to</param>
        /// <param name="warpAnimationDataSo">Animation data containing root motion information</param>
        /// <param name="maxWarpRMMultiplier">Maximum multiplier for root motion during warp frames</param>
        /// <param name="maxAngleToTarget">Maximum allowed angle (in degrees) between character forward and target direction</param>
        /// <returns>True if all warp conditions are satisfied, false otherwise</returns>
        public bool IsWarpPossible(Vector3 warpTargetPosition, WarpAnimationDataSO warpAnimationDataSo, float maxWarpRMMultiplier) {
            return IsFarEnoughAwayForMinimumWarp(warpTargetPosition, warpAnimationDataSo) 
                   && IsWarpSufficient(warpTargetPosition, warpAnimationDataSo, maxWarpRMMultiplier)
                   && !IsAngleToTargetTooHigh(warpTargetPosition, warpAnimationDataSo.maxAngleToTarget);
        }

        ///<summary> Checks if a warp to the target position is possible based on the Root Motion Animation until the warp start frame.
        /// Warp is not possible if we overshoot the target position before the warp was even started.</summary>
        public bool IsFarEnoughAwayForMinimumWarp(Vector3 warpTargetPosition, WarpAnimationDataSO warpAnimationDataSo) {
            var targetPosition = warpTargetPosition;
            
            // For the check subtract the offset from the target position towards the character
            var directionToTarget = (targetPosition - _animatedGameObject.position).normalized;
            var targetOffset = warpAnimationDataSo.endDistanceToTarget;
            targetPosition -= directionToTarget * targetOffset;
            
            // Convert target position to local space
            var localTargetPosition = _animatedGameObject.InverseTransformPoint(targetPosition);
            var localCurrentPosition = Vector3.zero;
    
            // Calculate the remaining distance to the target in local space
            var remainingDistance = localTargetPosition - localCurrentPosition;

            // Get the forward distance to the target
            var forwardDistance = remainingDistance.z;
    
            // Calculate the total root motion from the start of the animation to the warp start frame
            var rootMotionUntilStart = warpAnimationDataSo.totalRootMotionUntilWarpStartFrame;
            
            // TODO: We are only checking the z axis here, which is fine, but could also ask for x and just do Vect3.Distance
            
            // Check if the root motion magnitude is less than or equal to the forward distance
            // If true, the warp is possible; if false, the target is too far for the warp
            return Mathf.Abs(rootMotionUntilStart.z) <= Mathf.Abs(forwardDistance); // Abs to enable warping when target is behind the character
        }   
        
        /// <summary>Less than max Warp Distance? Based on RootMotionMovement + Movement in Warp Frames * Multiplier</summary>
        /// <param name="warpTargetPosition">The target where the Warp should end</param>
        /// <param name="warpAnimationDataSo">The Data Object of the Motion Warp you are trying to perform</param>
        /// <param name="maxWarpRMMultiplier">The Multiplier that is used to check if the Warp is possible.
        /// Example "maxWarpRMMultiplier" = 3, so 3x the Motion between Warp Start and Warp End</param>
        public bool IsWarpSufficient(Vector3 warpTargetPosition, WarpAnimationDataSO warpAnimationDataSo, float maxWarpRMMultiplier) {
            var targetPosition = warpTargetPosition;

            // For the check subtract the offset from the target position towards the character
            var directionToTarget = (targetPosition - _animatedGameObject.position).normalized;
            var targetOffset = warpAnimationDataSo.endDistanceToTarget;
            targetPosition -= directionToTarget * targetOffset;
            
            // Project the target location onto the local z-axis of the character
            var localTargetPosition = _animatedGameObject.InverseTransformPoint(targetPosition);

            // RM Distance between start and end frame
            var rootMotionInWarpFrames = warpAnimationDataSo.totalRootMotionBetweenWarpStartAndEndFrame;
            var totalRootMotion = warpAnimationDataSo.totalRootMotion;

            // TODO: We are only checking the z axis here, which is fine, but could also ask for x and just do Vect3.Distance
            var rootMotionDistanceInWarpFrames = rootMotionInWarpFrames.z;
            var totalRootMotionDistance = totalRootMotion.z;
            var rootMotionDistanceWithoutWarpFrames = totalRootMotionDistance - rootMotionDistanceInWarpFrames;

            // Local distance to check for difference in local space
            var distanceToTargetZ = Mathf.Abs(localTargetPosition.z);
            
            return rootMotionDistanceWithoutWarpFrames + rootMotionDistanceInWarpFrames * maxWarpRMMultiplier >= distanceToTargetZ;
        }
        
        /// <summary> Checks if the angle to the target is within the allowed range.</summary>
        public bool IsAngleToTargetTooHigh(Vector3 targetPosition, float maxAngleToTarget) {
            var directionToTarget = (targetPosition - _animatedGameObject.position).normalized;
            var angle = Vector3.Angle(_animatedGameObject.forward, directionToTarget);
            return angle > maxAngleToTarget;
        }
        
        public bool IsInWarpFrames(int currentFrame) {
            return currentFrame >= _warpAnimationDataSo.startFrame && currentFrame <= _warpAnimationDataSo.endFrame;
        }
        
        public bool IsBeforeWarpFrames(int currentFrame) {
            return currentFrame < _warpAnimationDataSo.startFrame;
        }
        
        public bool IsAfterWarpFrames(int currentFrame) {
            return currentFrame > _warpAnimationDataSo.endFrame;
        }
        
        public bool IsInitialized() {
            return _warpAnimationDataSo != null && _warpTarget != null;
        }
        
        #endregion
    }
}