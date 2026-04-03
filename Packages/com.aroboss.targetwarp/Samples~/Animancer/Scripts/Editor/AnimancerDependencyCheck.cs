using UnityEditor;
using UnityEngine;

namespace Aroboss.Motion_Warp.Samples.Animancer {
    [InitializeOnLoad]
    public static class AnimancerDependencyCheck {
        static AnimancerDependencyCheck() {
#if !ANIMANCER_INSTALLED
            Debug.LogError(
                "Welcome to the Animancer-Sample. Animancer is not installed. The Motion Warp Animancer integration will not work.\n\n" +
                "Please install Animancer from the Unity Asset Store or define the ANIMANCER_INSTALLED symbol " +
                "if you've installed it in a non-standard way.\n\n" +
                "Get Animancer: https://assetstore.unity.com/packages/tools/animation/animancer-pro-v8-293522"
            );
#endif
        }
    }
}
