using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aroboss.Motion_Warp.Samples.Animancer {
    public class DecalGroundSpawner : MonoBehaviour {
        [SerializeField] ParticleSystem decalParticles;
        [SerializeField] float timeUntilDecalSpawn = 0.5f;
        float _timer;
        bool _timerPassed;
        
        void Update() {
            if(_timerPassed) { return; }
            
            _timer += Time.deltaTime;
            if (!(_timer >= timeUntilDecalSpawn)) { return; }
            
            SpawnDecal();
            _timerPassed = true;
            _timer = 0;
        }
        
        void SpawnDecal() {
            var rayCastResults = new RaycastHit[10];
            var hitCount = Physics.RaycastNonAlloc(transform.position, Vector3.down, rayCastResults);

            if (hitCount <= 0) return;
            for (int i = 0; i < hitCount; i++) {
                var hit = rayCastResults[i];

                if (!(Vector3.Dot(hit.normal, Vector3.up) > 0.9f)) { continue; }
                
                Quaternion decalRotation = Quaternion.FromToRotation(Vector3.up, hit.normal);
                var hitPointAbove = hit.point + Vector3.up * 0.05f;
                var decalInstance = Instantiate(decalParticles, hitPointAbove, decalRotation);

                if (decalInstance.gameObject.scene != gameObject.scene) {
                    SceneManager.MoveGameObjectToScene(decalInstance.gameObject, gameObject.scene);
                }
                return;
            }
        }
    }
}