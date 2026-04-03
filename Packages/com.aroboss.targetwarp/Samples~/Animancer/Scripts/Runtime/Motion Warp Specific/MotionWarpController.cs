#if ANIMANCER_INSTALLED
using System;
using System.Collections.Generic;
using System.Linq;
using Animancer;
using UnityEngine;

#if INPUT_SYSTEM_INSTALLED
using UnityEngine.InputSystem;
#endif

namespace Aroboss.Motion_Warp.Samples.Animancer {
    public class MotionWarpController : BaseMotionWarpController {
        [SerializeField] WarpInputMapping[] warpInputMappings; 

        // Printing the controls to the Screen
        public string[] GetWarpInputMappingInputNames() {
            var names = new string[warpInputMappings.Length];
            for (var i = 0; i < warpInputMappings.Length; i++) {
                names[i] = warpInputMappings[i].GetKeyboardInputValueName();
            }
            return names;
        } 
        
        const float NinetyPercent = 0.9f;
        AnimancerState _warpAnimationState;
        AnimancerEvent _warpAnimationEndedEvent;
        
        Camera _mainCamera;
        
        void Awake() {
            _mainCamera = Camera.main;
            
            if(_mainCamera == null) {
                Debug.LogError("No Main Camera found in the scene. Please assign a camera to the Main Camera tag.", transform);
            }
        }

        protected override void Start() {
            base.Start();

            _warpAnimationEndedEvent = new AnimancerEvent(NinetyPercent, DisableMotionWarp);
        }
        
        /// <summary>Adding the inputmappinglength check to the IsInitialized Method from our Parent Class</summary>
        protected override bool IsInitialized() {
            return base.IsInitialized()
                   && warpInputMappings.Length > 0;
        }

        // Update is called once per frame
        protected void Update() {
            if (!IsInitialized()) {
                Debug.LogError("Not Initialized correctly, check the references.", transform);
                return;
            }
           
            // Exit Condition for the Warp Animation
            if (MotionWarpingCalculator.IsInitialized()) { return; }
            
            // Check if our Warp Animation State is playing
            if (_warpAnimationState is { IsPlaying: true }) { return; }

            // Get Warp Animation Data from the Key that was pressed
            var activeWarpMapping = ActiveWarpDataObject();
            if (activeWarpMapping == null) { return; }
            
            if (staticWarpTarget != null) {
                TriggerWarp(activeWarpMapping, staticWarpTarget, staticWarpTarget);
            }
            else {
                var potentialEntities = FindPotentialEntities(Entity.EEntityType.Enemy);
                var closestEntity = GetClosestEntity(potentialEntities);
                
                TriggerWarp(activeWarpMapping, closestEntity.transform, closestEntity.transform);
            }
        }
        
        /// <param name="activeWarpInputMapping">The one that was activated via mouse/keyboard</param>
        /// <param name="actualTarget">Your Actual Target, for example the Enemy you are trying to attack</param>
        /// <param name="warpTarget">Your created warp target to warp close to the actual target.
        /// Could be your static target, could be your dynamic target</param>
        void TriggerWarp(WarpInputMapping activeWarpInputMapping, Transform actualTarget, Transform warpTarget) {
            var activeWarpAnimationData = activeWarpInputMapping.warpAnimationData;
            
            // Warp possible?
            if (!MotionWarpingCalculator.IsWarpPossible(warpTarget.position, 
                    activeWarpAnimationData,
                    warpMaxRMMultiplier)) {
                return;
            }

            // Is the animation paired? If so, trigger the paired logic
            var pairedWarpAnimationData = activeWarpAnimationData as PairedWarpAnimationDataSO;
            if (pairedWarpAnimationData) {
                TriggerPairedAnimation(pairedWarpAnimationData, actualTarget);
            }
            
            // Rotate Enemy Towards Self
            if (actualTarget.TryGetComponent(out Enemy enemy)) {
                enemy.FaceTransform(transform, pairedWarpAnimationData
                    ? pairedWarpAnimationData.pairPartnerYRotationOffset
                    : 0f);
            }
            
            // Transition to the Warp Animation Clip
            _warpAnimationState = animancerComponent.States.GetOrCreate(activeWarpAnimationData.clip);
            
            // Play the Animation
            animancerComponent.Play(_warpAnimationState);
            
            // Setup WarpAnim-Ended Event
            _warpAnimationState.SharedEvents ??= new AnimancerEvent.Sequence { _warpAnimationEndedEvent };
            
            // Here our Warp is Triggered!
            EnableMotionWarp(activeWarpAnimationData, warpTarget);
        }

        /// <summary>Trigger the paired animation on the <see cref="pairedAnimationPartner"/>.</summary>
        /// <param name="pairWarpAnimationDataSO">The paired animation data object.</param>
        /// <param name="pairedAnimationPartner">The transform of the paired animation partner:
        /// We will try to get the Enemy Component from that one and trigger the Paired Animation on it.</param>
        void TriggerPairedAnimation(PairedWarpAnimationDataSO pairWarpAnimationDataSO, Transform pairedAnimationPartner) {
            // Trigger paired animation on the pivot of our target (so the enemy)
            if (pairedAnimationPartner.TryGetComponent(out Enemy enemy)) {
                enemy.TriggerPairedAnimation(pairWarpAnimationDataSO.pairedClipPassiva);
            }
            
            // Stop Moving the Enemy if its patrolling
            if (pairedAnimationPartner.TryGetComponent(out Patroller patroller)) {
                patroller.StopMovement();
            }
        }

        /// <summary>
        /// Active = Key that is associated with it was pressed
        /// </summary>
        /// <returns></returns>
        WarpInputMapping ActiveWarpDataObject() {
            foreach (var mapping in warpInputMappings) {
                if (!mapping.IsInputTriggered() || mapping.warpAnimationData == null) { continue; }
                
                return mapping;
            }

            return null;
        }
        
        /// <returns>All Entities of type Enemy</returns>
        IEnumerable<Entity> FindPotentialEntities(Entity.EEntityType entityType) {
            // Default implementation: Find all Enemy objects
            return FindObjectsByType<Entity>(FindObjectsSortMode.None)
                .Where(entity => entity.EntityType == entityType);
        }
        
        /// <returns>The closest entity to the player, based on the camera's forward direction.</returns>
        Entity GetClosestEntity(IEnumerable<Entity> targets) {
            return targets.OrderBy(target => {
                // Get direction from player to enemy
                var directionToEnemy = target.transform.position - transform.position;

                // Calculate dot product between camera forward and direction to enemy
                // Higher dot product means enemy is more in front of camera view
                var dotProduct = Vector3.Dot(_mainCamera.transform.forward, directionToEnemy.normalized);

                // Return negative dot product to prioritize enemies most aligned with camera view
                // (most negative value will be first in OrderBy)
                return -dotProduct;
            }).FirstOrDefault();
        }
        
        /// <summary>
        /// Maps keyboard inputs to specific warp animation data, allowing different warp animations 
        /// to be triggered by different keys.
        /// </summary>
        /// <remarks>
        /// This class creates configurable input mappings in the Unity Inspector.
        /// Each mapping connects a keyboard key to a specific warp animation, enabling the player
        /// to perform different types of warps (attacks, dodges, etc.) with different key presses.
        /// </remarks>
        [Serializable]
        public class WarpInputMapping { 
            [Tooltip("Warp Animation Data Object that you created")]
            public WarpAnimationDataSO warpAnimationData;

            public string GetKeyboardInputValueName() {
                var keyboardInputValueName = keyboardInputValue.ToString();
                
                if(keyboardInputValueName == string.Empty) {
                    Debug.LogError($"No Keyboard Input Value found for {warpAnimationData.name}. Please check the input mapping.");
                    return string.Empty;
                }
                
                return keyboardInputValueName;
            }
            
#if INPUT_SYSTEM_INSTALLED
            // Mouse
            [Tooltip("Keyboard - Inputbinding")]
            public Key keyboardInputValue = Key.None;
            
            public bool IsInputTriggered() {
                return Keyboard.current != null 
                       && Keyboard.current[keyboardInputValue].wasPressedThisFrame;
            }
#else
            [Tooltip("Input  for the Warping")]
            public KeyCode keyboardInputValue = KeyCode.None;

            public bool IsInputTriggered() {
                return Input.GetKeyDown(keyboardInputValue);
            }
#endif
        }
    }
}
#endif
