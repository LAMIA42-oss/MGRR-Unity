#if ANIMANCER_INSTALLED
using Animancer;
using UnityEngine;
using UnityEngine.AI;

namespace Aroboss.Motion_Warp.Samples.Animancer {
    public abstract class BaseMotionWarpController : MonoBehaviour {
        [Header("Settings")]
        [Tooltip("The maximum distance the character can warp to => Multiplier of the Motion in the Warp Frames")]
        [SerializeField]
        protected float warpMaxRMMultiplier = 5f;

        [Tooltip("The maximum angle the character can warp to 0 -> 180 degrees")] [SerializeField]
        protected float maxAngleToTarget = 180f;
        

        [Header("References")] 
        [SerializeField] protected AnimancerComponent animancerComponent;

        [Tooltip("Component that applies our Root Motion")] [SerializeField]
        protected RootMotionApplier rootMotionApplier;

        [Tooltip("Static Target Transform to warp to")] [SerializeField]
        protected Transform staticWarpTarget;

        [Tooltip("Components that will be disabled for the Warp! E.g. CharacterController, Rigidbody, NavMeshAgent")]
        [SerializeField]
        protected Component[] componentsToDisable;

        protected RootMotionWarpingCalculator MotionWarpingCalculator;

        // Initializing the Warp
        protected virtual void Start() {
            // We are moving and rotating ourself.
            // if we had a ModelRoot, we could also rotate that one and move self.
            MotionWarpingCalculator = new RootMotionWarpingCalculator(transform, transform);
            rootMotionApplier.RootMotionWarpingCalculator = MotionWarpingCalculator;

            if (!IsInitialized()) {
                Debug.LogError("Not Initialized correctly, check the references.", transform);
            }
        }
        
        /// <summary>
        /// Checks if the essential components for motion warping are initialized.
        /// This method can be overridden to include additional initialization checks specific to derived classes.
        /// Make sure to call base.IsInitialized() in your derived class.
        /// </summary>
        protected virtual bool IsInitialized() {
            return animancerComponent is not null
                   && MotionWarpingCalculator is not null
                   && rootMotionApplier is not null;
        }

        /// <summary>
        /// Enables motion warping with the specified animation data and static target transform.
        /// Use for static targets.
        /// Make sure to call base.EnableMotionWarp() in your derived class.
        /// </summary>
        /// <param name="rootMotionAnimationData">The animation data for motion warping.</param>
        /// <param name="warpTarget">The static Transform target to warp to.</param>
        protected virtual void EnableMotionWarp(WarpAnimationDataSO rootMotionAnimationData, Transform warpTarget) {
            MotionWarpingCalculator.SetWarpAnimationAndTarget(
                warpTarget,
                rootMotionAnimationData,
                transform.position);
            
            SwitchDisableComponents(false);
            rootMotionApplier.EnableRootMotion(true);
        }

        /// <summary>
        /// Disables motion warping and resets all conditions.
        /// This method can be overridden to add custom logic for disabling motion warping
        /// Make sure to call base.DisableMotionWarp() in your derived class.
        /// </summary>
        protected virtual void DisableMotionWarp() {
            MotionWarpingCalculator.NullAllConditions();
            SwitchDisableComponents(true);
            rootMotionApplier.EnableRootMotion(false);
        }

        /// <summary>
        /// Enables or disables <see cref="componentsToDisable"/> based on the <paramref name="enable"/> parameter.
        /// The switching logic is based on the type of component, e.g. cant disable a rigidbody.
        /// </summary>
        protected virtual void SwitchDisableComponents(bool enable) {
            foreach (var component in componentsToDisable) {
                switch (component) {
                    case CharacterController controller:
                        controller.enabled = enable;
                        break;
                    case Rigidbody rigidBody:
                        rigidBody.isKinematic = !enable;
                        rigidBody.useGravity = enable;
                        break;
                    case NavMeshAgent agent:
                        agent.enabled = enable;
                        break;
                    case MonoBehaviour monoBehaviour:
                        monoBehaviour.enabled = enable;
                        break;
                }
            }
        }
    }
}
#endif