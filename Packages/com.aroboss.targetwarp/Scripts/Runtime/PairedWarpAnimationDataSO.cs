using UnityEngine;

namespace Aroboss.Motion_Warp {
    [CreateAssetMenu(fileName = "Paired Warp Animation", menuName = "Motion Warping/Paired Warp Animation")]
    public class PairedWarpAnimationDataSO : WarpAnimationDataSO {
        [Header("Paired Animation")]
        public AnimationClip pairedClipPassiva;
        [Range(-180, 180)]
        public float pairPartnerYRotationOffset;
    }
}