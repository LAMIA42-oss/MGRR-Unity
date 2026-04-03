using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Aroboss.Motion_Warp.Editor {
    [CustomPreview(typeof(RootMotionAnimationDataSO))]
    public class AnimationObjectPreview : ObjectPreview {
        // cache the preview editor properties
        static FieldInfo _cachedAvatarPreviewField;
        static FieldInfo _cachedTimeControlField;
        static FieldInfo _cachedStopTimeField;
        static System.Type _unityAnimationClipEditorType;
        
        UnityEditor.Editor _preview;
        int _animationClipId;
        
        public override void Initialize(Object[] targets) {
            base.Initialize(targets);
            if (targets.Length > 1 || Application.isPlaying) { return; }

            SourceAnimationClipEditorFields(); 

            AnimationClip clip = GetAnimationClip(target as RootMotionAnimationDataSO);
            if (clip != null) {
                CreateSpecificEditor(clip); // Geändert
                if (_preview != null) {
                    _animationClipId = clip.GetInstanceID();
                }
            }
        }
        
        void CreateSpecificEditor(AnimationClip clip) {
            CleanupPreviewEditor(); 
            if (clip == null) return;

            if (_unityAnimationClipEditorType != null) {
                _preview = UnityEditor.Editor.CreateEditor(clip, _unityAnimationClipEditorType);
            } else {
                Debug.LogWarning("[AnimationObjectPreview] UnityEditor.AnimationClipEditor type not available, falling back to default editor creation.");
                _preview = UnityEditor.Editor.CreateEditor(clip);
            }

            if (_preview == null) {
                Debug.LogError($"[AnimationObjectPreview] Failed to create editor for AnimationClip '{clip.name}'.");
                return;
            }

            // Wichtig: Versuchen Sie, die interne Initialisierung des Editors zu erzwingen.
            // Die HasPreviewGUI()-Methode des AnimationClipEditor ruft intern SetupPreview() auf,
            // welche m_AvatarPreview initialisiert. Dies ist notwendig, bevor
            // _preview.OnInteractivePreviewGUI() aufgerufen wird oder UpdateAnimationClipEditor darauf zugreift.
            if ((_unityAnimationClipEditorType != null && _preview.GetType() == _unityAnimationClipEditorType) ||
                _preview.GetType().FullName == "UnityEditor.AnimationClipEditor") {
                _preview.HasPreviewGUI(); // Dies sollte m_AvatarPreview initialisieren.
            }
        }

        static void SourceAnimationClipEditorFields() {
            // Nur einmal ausführen
            if (_unityAnimationClipEditorType != null && _cachedAvatarPreviewField != null) { return; }

            var editorAssembly = typeof(UnityEditor.Editor).Assembly;

            _unityAnimationClipEditorType = editorAssembly.GetType("UnityEditor.AnimationClipEditor");
            if (_unityAnimationClipEditorType == null) {
                // Fallback, falls der direkte Typenname nicht funktioniert
                _unityAnimationClipEditorType = editorAssembly.GetTypes()
                    .FirstOrDefault(t => t.Name == "AnimationClipEditor" && t.Namespace == "UnityEditor");
            }

            if (_unityAnimationClipEditorType != null) {
                _cachedAvatarPreviewField = _unityAnimationClipEditorType.GetField("m_AvatarPreview", BindingFlags.NonPublic | BindingFlags.Instance);
            } else {
                Debug.LogError("[AnimationObjectPreview] UnityEditor.AnimationClipEditor type not found.");
                return;
            }

            var avatarPreviewType = editorAssembly.GetType("UnityEditor.AvatarPreview");
            if (avatarPreviewType != null) {
                _cachedTimeControlField = avatarPreviewType.GetField("timeControl", BindingFlags.Public | BindingFlags.Instance);
            } else {
                Debug.LogError("[AnimationObjectPreview] UnityEditor.AvatarPreview type not found.");
            }

            var timeControlType = editorAssembly.GetType("UnityEditor.TimeControl");
            if (timeControlType != null) {
                _cachedStopTimeField = timeControlType.GetField("stopTime", BindingFlags.Public | BindingFlags.Instance);
            } else {
                Debug.LogError("[AnimationObjectPreview] UnityEditor.TimeControl type not found.");
            }

            if (_cachedAvatarPreviewField == null) Debug.LogError("[AnimationObjectPreview] Field 'm_AvatarPreview' not found in AnimationClipEditor.");
            if (_cachedTimeControlField == null) Debug.LogError("[AnimationObjectPreview] Field 'timeControl' not found in AvatarPreview.");
            if (_cachedStopTimeField == null) Debug.LogError("[AnimationObjectPreview] Field 'stopTime' not found in TimeControl.");
        }

        public override void Cleanup() {
            base.Cleanup();
            CleanupPreviewEditor();
        }
        
        public override bool HasPreviewGUI() {
            AnimationClip clip = GetAnimationClip(target as RootMotionAnimationDataSO);

            if (clip == null) {
                // Wenn kein Clip vorhanden ist, haben wir definitiv keine Vorschau.
                return false;
            }

            // Wenn ein Clip vorhanden ist, beabsichtigen wir, eine Vorschau anzuzeigen.
            // OnInteractivePreviewGUI wird versuchen, den korrekten Editor zu erstellen oder zu verwenden.
            // Wenn _preview bereits unser gewünschter Typ ist und dessen HasPreviewGUI() false zurückgibt (z.B. weil es intern nicht bereit ist),
            // dann sollten wir das respektieren. Ansonsten, wenn ein Clip da ist, sagen wir true.
            if (_preview != null && _preview.GetType() == _unityAnimationClipEditorType) {
                return _preview.HasPreviewGUI(); 
            }
            
            // Wenn _preview null ist oder nicht unser Typ, aber ein Clip existiert,
            // dann geben wir true zurück, damit OnInteractivePreviewGUI aufgerufen wird und den Editor erstellen/korrigieren kann.
            return true; 
        }
        
        public override void OnInteractivePreviewGUI(Rect rect, GUIStyle background) {
            var clip = GetAnimationClip(target as RootMotionAnimationDataSO);

            // Überprüfen, ob der Editor neu erstellt werden muss (Clip geändert oder falscher Typ)
            if (clip != null && (_preview == null || clip.GetInstanceID() != _animationClipId || (_unityAnimationClipEditorType != null && _preview.GetType() != _unityAnimationClipEditorType))) {
                CreateSpecificEditor(clip); // Geändert
                if (_preview != null) {
                    _animationClipId = clip.GetInstanceID();
                } else {
                    EditorGUI.LabelField(rect, "Failed to create preview.", EditorStyles.centeredGreyMiniLabel);
                    return; 
                }
            } else if (clip == null && _preview != null) {
                // Clip wurde entfernt, Editor bereinigen
                CleanupPreviewEditor();
            }
            
            if (_preview == null) {
                EditorGUI.LabelField(rect, "No preview available or clip is null.", EditorStyles.centeredGreyMiniLabel);
                return;
            }

            // Sicherstellen, dass der Editor der Unity-Editor ist, bevor er manipuliert wird
            if (_unityAnimationClipEditorType != null && _preview.GetType() == _unityAnimationClipEditorType) {
                 UpdateAnimationClipEditor(_preview, clip);
            } else if (_preview.GetType().FullName == "UnityEditor.AnimationClipEditor") { 
                // Fallback, falls _unityAnimationClipEditorType null war, aber der Name übereinstimmt
                UpdateAnimationClipEditor(_preview, clip);
            }
            // Wenn es sich um einen Animancer-Editor handelt, wird UpdateAnimationClipEditor nicht aufgerufen.

            _preview.OnInteractivePreviewGUI(rect, background);
        }

        void UpdateAnimationClipEditor(UnityEditor.Editor editorInstance, AnimationClip currentClip) {
            if (_cachedAvatarPreviewField == null || _cachedTimeControlField == null || _cachedStopTimeField == null || currentClip == null || editorInstance == null) {
                return;
            }

            // Zusätzliche Typprüfung
            if (_unityAnimationClipEditorType != null && editorInstance.GetType() != _unityAnimationClipEditorType) {
                // Nicht der erwartete Editor-Typ, um Fehler zu vermeiden.
                // Dies sollte nicht passieren, wenn CreateSpecificEditor korrekt funktioniert.
                return;
            }

            try {
                var avatarPreview = _cachedAvatarPreviewField.GetValue(editorInstance);
                if (avatarPreview == null) {
                    return;
                }

                var timeControl = _cachedTimeControlField.GetValue(avatarPreview);
                if (timeControl == null) {
                    return;
                }

                _cachedStopTimeField.SetValue(timeControl, currentClip.length);
            } catch (System.Exception ex) {
                Debug.LogWarning($"[AnimationObjectPreview] Failed to update animation clip editor properties via reflection: {ex.Message}");
            }
        }

        AnimationClip GetAnimationClip(RootMotionAnimationDataSO rootMotionAnimationDataSo) {
            return rootMotionAnimationDataSo?.clip;
        }
        
        void CleanupPreviewEditor() {
            if (_preview == null) { return; }
            
            Object.DestroyImmediate(_preview);
            _preview = null;
        }
    }
}
