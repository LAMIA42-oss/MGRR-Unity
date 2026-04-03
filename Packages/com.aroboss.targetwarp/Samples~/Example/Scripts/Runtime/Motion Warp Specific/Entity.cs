using UnityEngine;

namespace Aroboss.Motion_Warp.Samples.Mecanim {
    public class Entity : MonoBehaviour {
        [SerializeField] EEntityType entityType;
        public EEntityType EntityType => entityType;
        public enum EEntityType {
            Player,
            Enemy,
        }
    }
}
