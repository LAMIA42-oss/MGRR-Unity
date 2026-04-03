using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Aroboss.Motion_Warp.Samples.Animancer {
    public class AnimEventEffect : MonoBehaviour {
        [SerializeField] AudioSource audioSource;
        [SerializeField] List<Effect> specialAnimEvents;
        
        // Every AnimationEvent needs the Name AnimEffect. The string parameter must match the Effect instance string parameter
        // To trigger a specific Effect from the Array
        void AnimEffect(string eventName) {
            if(specialAnimEvents.Count <= 0) { return; }
            
            if (string.IsNullOrEmpty(eventName)) {
                Debug.LogWarning("Event string is null or empty");
                return;
            }
            
            var matchedEvent = specialAnimEvents.Find(e => e.eventName == eventName);
            
            matchedEvent?.PlaySound(audioSource);
            matchedEvent?.action?.Invoke();
        }

        [System.Serializable]
        public class Effect {
            [Tooltip("The String Parameter that must match the Animation Event string parameter")]
            public string eventName;
            public AudioClip[] sounds;
            public UnityEvent action;
            public float pitchStart = 1f;
            public float pitchManipulationOffsetHigh;
            public float pitchManipulationOffsetLow;
            
            public void PlaySound(AudioSource audioSource) {
                if (sounds.Length <= 0 || audioSource == null) { return; }
                
                audioSource.pitch = pitchStart + Random.Range(pitchManipulationOffsetHigh, -pitchManipulationOffsetLow);
                var sound = sounds[Random.Range(0, sounds.Length)];
                audioSource.PlayOneShot(sound);
            }
        }
    }
}
