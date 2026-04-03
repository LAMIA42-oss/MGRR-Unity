using UnityEngine;
#if INPUT_SYSTEM_INSTALLED
using UnityEngine.InputSystem;
#endif

namespace Aroboss.Motion_Warp.Samples.Animancer {
    public class CameraControls : MonoBehaviour
    {
        [Tooltip("The follow target set in the Cinemachine Virtual Camera that the camera will follow")]
        public GameObject CameraTargetFollow;

        [Tooltip("How far in degrees can you move the camera up")]
        public float TopClamp = 70.0f;

        [Tooltip("How far in degrees can you move the camera down")]
        public float BottomClamp = -30.0f;

        [Tooltip("Additional degress to override the camera. Useful for fine tuning camera position when locked")]
        public float CameraAngleOverride = 0.0f;

        [Tooltip("For locking the camera position on all axis")]
        public bool LockCameraPosition = false;

        const float Threshold = 0.01f;

        float _targetYaw;
        float _targetPitch;

        void Start() {
            _targetYaw = CameraTargetFollow.transform.eulerAngles.y;
        }

        void LateUpdate() {
            CameraRotation();
        }

        private void CameraRotation()
        {
            // if there is an input and camera position is not fixed
            if (
#if INPUT_SYSTEM_INSTALLED
                Mouse.current != null && Mouse.current.position.ReadValue().sqrMagnitude
#else
                Input.mousePosition.sqrMagnitude
#endif
                >= Threshold && !LockCameraPosition)
            {
                //Don't multiply mouse input by Time.deltaTime for mouse input
                float mouseSensitivity = 5f; // Using only mouse input, so no need for deltaTime

                // Then in your camera rotation code
#if INPUT_SYSTEM_INSTALLED
                float newInputSystemSensitivityFactor = 0.1f;
                float mouseX = 0;
                float mouseY = 0;
                
                if(Mouse.current != null){
                    mouseX = Mouse.current.delta.x.ReadValue() * newInputSystemSensitivityFactor;
                    mouseY = Mouse.current.delta.y.ReadValue() * newInputSystemSensitivityFactor;
                }
#else
                float mouseX = Input.GetAxis("Mouse X");
                float mouseY = Input.GetAxis("Mouse Y");
#endif

                _targetYaw += mouseX * mouseSensitivity;
                _targetPitch += -mouseY * mouseSensitivity; // Negative for proper mouse orientation
            }

            // clamp our rotations so our values are limited 360 degrees
            _targetYaw = ClampAngle(_targetYaw, float.MinValue, float.MaxValue);
            _targetPitch = ClampAngle(_targetPitch, BottomClamp, TopClamp);

            // Cinemachine will follow this target
            CameraTargetFollow.transform.rotation = Quaternion.Euler(_targetPitch + CameraAngleOverride,
                _targetYaw, 0.0f);
        }
    
        private static float ClampAngle(float lfAngle, float lfMin, float lfMax)
        {
            if (lfAngle < -360f) lfAngle += 360f;
            if (lfAngle > 360f) lfAngle -= 360f;
            return Mathf.Clamp(lfAngle, lfMin, lfMax);
        }

    }
}
