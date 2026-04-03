using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace Aroboss.Motion_Warp.Samples.Animancer {
    public class UIShowControls : MonoBehaviour {
        [SerializeField] Text controlsText;
        void Start() {
#if ANIMANCER_INSTALLED
            var motionWarpController = FindObjectsByType<MotionWarpController>(FindObjectsSortMode.None).First();
            if(motionWarpController == null) { return; }
            
            var allInputNames = motionWarpController.GetWarpInputMappingInputNames();
            var allsInputNamesJoined = string.Join(" & ", allInputNames);
            
            // Print the first three controls:
            
            controlsText.text = $"<color=green><b>Attacks:</b> {allsInputNamesJoined}</color>";
#endif
        }
    }
}
