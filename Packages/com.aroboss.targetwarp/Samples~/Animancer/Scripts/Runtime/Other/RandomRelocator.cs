using UnityEngine;
using UnityEngine.Events;

namespace Aroboss.Motion_Warp.Samples.Animancer {
    public class RandomRelocator : MonoBehaviour {
        [SerializeField] float waitTimeBeforeRelocate = 5f;
        [SerializeField] float relocateRange = 10f;
        [Tooltip("This can be used to trigger the StaticWarp")]
        [SerializeField] UnityEvent<Transform> onRelocate;
        float _currentWaitTime;

        void Update() {
            _currentWaitTime += Time.deltaTime;
            if (_currentWaitTime >= waitTimeBeforeRelocate) {
                _currentWaitTime = 0;
                Relocate();
            }
        }

        void Relocate() {
            var randomX = transform.position.x + Random.Range(-relocateRange, relocateRange);
            var randomZ = transform.position.z + Random.Range(-relocateRange, relocateRange);
            transform.position = new Vector3(
                randomX,
                transform.position.y,
                randomZ
            );
            onRelocate?.Invoke(transform);
        }
    }
}
