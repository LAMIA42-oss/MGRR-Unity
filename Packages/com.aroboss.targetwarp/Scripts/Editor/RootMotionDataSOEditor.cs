using UnityEngine;
using UnityEditor;

namespace Aroboss.Motion_Warp.Editor {
    [CustomEditor(typeof(RootMotionAnimationDataSO), true)]
    public class RootMotionDataSOEditor : UnityEditor.Editor {
        public override void OnInspectorGUI() {
            DrawDefaultInspector();

            if (target is RootMotionAnimationDataSO targetSo) {
                if (GUILayout.Button("Precompute Root Motion", GUILayout.Height(40))) {
                    targetSo.PrecomputeRootMotion();
                    EditorUtility.SetDirty(targetSo);
                }
            }
        }
    }
}