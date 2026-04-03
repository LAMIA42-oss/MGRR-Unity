using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;

namespace Aroboss.Motion_Warp.Samples.Animancer {
    public class VisionConeTrigger : MonoBehaviour {
        [Header("Vision Cone")]
        [SerializeField] float visionAngle = 60f;
        [SerializeField] float visionDistance = 15f;
        [SerializeField] float queryInterval = 0.5f;
        [SerializeField] UnityEvent<Transform> closestEntityFound;
        IEnumerable<Entity> _potentialWarpTargets;
        
        float _currentQueryTime;

        void Start() {
            _potentialWarpTargets = FindPotentialWarpTargets();
        }

        void Update() {
            _currentQueryTime += Time.deltaTime;
            if (_currentQueryTime < queryInterval) { return; }
            
            _currentQueryTime = 0;
            var closestEntity = GetClosestEntity(_potentialWarpTargets);
            
            if(closestEntity == null) { return; }
            
            closestEntityFound?.Invoke(closestEntity.transform);
        }
        
        IEnumerable<Entity> FindPotentialWarpTargets() {
            return FindObjectsByType<Entity>(FindObjectsSortMode.None)
                // Find all entities associated with the player
                .Where(entity => entity.EntityType == Entity.EEntityType.Player);
        }

        Entity GetClosestEntity(IEnumerable<Entity> targets) {
            return targets.Where(entity => {
                // Vision Cone Check
                var directionToTarget = entity.transform.position - transform.position;
                var distance = directionToTarget.magnitude;

                // Check if the target is within the vision distance
                if (distance > visionDistance)
                    return false;

                // Check angle
                var angle = Vector3.Angle(transform.forward, directionToTarget);
                return angle <= visionAngle / 2f;
            }).FirstOrDefault();
        }
        
        void OnDrawGizmos() {
            Gizmos.color = Color.yellow;
            var selfPosition = transform.position;
            
            var forward = transform.forward * visionDistance;
            var leftBoundary = Quaternion.Euler(0, -visionAngle / 2, 0) * forward;
            var rightBoundary = Quaternion.Euler(0, visionAngle / 2, 0) * forward;

            Gizmos.DrawRay(selfPosition, forward);
            Gizmos.DrawRay(selfPosition, leftBoundary);
            Gizmos.DrawRay(selfPosition, rightBoundary);
            
            DrawVisionConeArc();

            return;
            
            void DrawVisionConeArc() {
                const int segments = 20;
                var angleStep = visionAngle / segments;
                var previousPoint = selfPosition + Quaternion.Euler(0, -visionAngle / 2, 0) * transform.forward * visionDistance;

                for (var i = 1; i <= segments; i++) {
                    var currentAngle = -visionAngle / 2 + i * angleStep;
                    var currentPoint = selfPosition + Quaternion.Euler(0, currentAngle, 0) * transform.forward * visionDistance;
                    Gizmos.DrawLine(previousPoint, currentPoint);
                    previousPoint = currentPoint;
                }
            }
        }
    }
}
