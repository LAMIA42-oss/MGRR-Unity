using UnityEngine;
using System.Collections.Generic;

namespace Aroboss.Motion_Warp.Samples.Animancer {
    public class Patroller : MonoBehaviour {
        [SerializeField] Transform wayPointsParent;
        [SerializeField] float moveSpeed = 1.2f;
        [SerializeField] float waypointReachedDistance = 0.1f;
        [SerializeField] bool allowMovement = true;
        [SerializeField] float timeUntilResetMove = 4f;

        readonly List<Transform> _waypoints = new();
        int _currentWaypointIndex;
        float _patrolTimeoutTimer;

        void Start() {
            if (wayPointsParent == null) {
                Debug.LogError("Waypoints parent is not assigned.");
                return;
            }

            foreach (Transform child in wayPointsParent) {
                _waypoints.Add(child);
            }
            wayPointsParent.SetParent(null);

            if (_waypoints.Count == 0) {
                Debug.LogError("No waypoints found under the specified parent.");
                return;
            }
            _currentWaypointIndex = 0;
        }

        void Update() {
            if(!allowMovement) {
                // We are not allowed to move, so we wait until the timer is up
                _patrolTimeoutTimer += Time.deltaTime;
                if (_patrolTimeoutTimer > timeUntilResetMove) {
                    _patrolTimeoutTimer = 0;
                    allowMovement = true;
                }
                return;
            }
            
            if (_waypoints.Count > 0) {
                MoveToWaypoint();
            }
        }

        void MoveToWaypoint() {
            if (_currentWaypointIndex < 0 || _currentWaypointIndex >= _waypoints.Count || !_waypoints[_currentWaypointIndex]) {
                return;
            }
            
            var targetWaypoint = _waypoints[_currentWaypointIndex];
            
            // Calculate direction to the waypoint
            var directionToWaypoint = targetWaypoint.position - transform.position;
            var distanceToWaypoint = directionToWaypoint.magnitude;
            
            // If we've reached the waypoint, move to the next one
            if (distanceToWaypoint <= waypointReachedDistance) {
                AdvanceToNextWaypoint();
            } else {
                // Move towards the waypoint
                Vector3 normalizedDirection = directionToWaypoint.normalized;
                transform.position += normalizedDirection * (moveSpeed * Time.deltaTime);
            }
        }
        
        void AdvanceToNextWaypoint() {
            if (_waypoints.Count <= 1) return;
            
            _currentWaypointIndex++;
                
            if (_currentWaypointIndex >= _waypoints.Count) {
                _currentWaypointIndex = 0;
            }
        }
        
        public void StopMovement() {
            allowMovement = false;
            _patrolTimeoutTimer = 0;
        }
    }
}