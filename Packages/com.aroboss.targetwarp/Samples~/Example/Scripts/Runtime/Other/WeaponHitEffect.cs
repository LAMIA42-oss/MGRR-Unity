using UnityEngine;

namespace Aroboss.Motion_Warp.Samples.Mecanim {
    public class WeaponHitEffect : MonoBehaviour {
        [SerializeField] Entity.EEntityType targetEntityType = Entity.EEntityType.Enemy;
        
        void OnTriggerEnter(Collider other) {
            if (!other.TryGetComponent(out Entity entity)) { return; }
            if(entity.EntityType != targetEntityType) { return; }
            
            if (entity.TryGetComponent(out Enemy enemy)) {
                enemy.TakeDamage();
            }
        }
    }
}
