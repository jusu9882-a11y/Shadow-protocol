using UnityEngine;
using UnityEngine.EventSystems;
using ShadowProtocol.Combat;

namespace ShadowProtocol.Player
{
    public sealed class ThirdPersonCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 2.2f, -4.5f);
        [SerializeField] private Vector3 aimingOffset = new Vector3(0.62f, 1.75f, -2.8f);
        [SerializeField, Min(1f)] private float normalFieldOfView = 60f;
        [SerializeField, Min(1f)] private float aimingFieldOfView = 48f;
        [SerializeField, Min(0f)] private float aimTransitionSharpness = 10f;
        [SerializeField, Min(0f)] private float followSharpness = 12f;
        [SerializeField, Min(0f)] private float lookHeight = 1.4f;
        [SerializeField, Min(0f)] private float touchLookSensitivity = 0.12f;
        [SerializeField] private float minimumPitch = -12f;
        [SerializeField] private float maximumPitch = 35f;

        private float yaw;
        private float pitch = 12f;
        private bool initialized;
        private Camera attachedCamera;

        private void Start()
        {
            attachedCamera = GetComponent<Camera>();
            if (attachedCamera != null) attachedCamera.fieldOfView = normalFieldOfView;
            if (target != null)
            {
                yaw = target.eulerAngles.y;
                initialized = true;
            }
        }

        private void LateUpdate()
        {
            if (target == null) return;
            if (!initialized)
            {
                yaw = target.eulerAngles.y;
                initialized = true;
            }

            ReadLookInput();
            bool aiming = Input.GetMouseButton(1) || TouchCombatInput.AimHeld;
            float aimBlend = 1f - Mathf.Exp(-aimTransitionSharpness * Time.deltaTime);
            Vector3 cameraOffset = aiming ? aimingOffset : offset;
            Quaternion orbit = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 desired = target.position + orbit * cameraOffset;
            float blend = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
            if (attachedCamera != null)
                attachedCamera.fieldOfView = Mathf.Lerp(attachedCamera.fieldOfView, aiming ? aimingFieldOfView : normalFieldOfView, aimBlend);
            transform.position = Vector3.Lerp(transform.position, desired, blend);

            Vector3 lookPoint = target.position + Vector3.up * lookHeight;
            Quaternion lookRotation = Quaternion.LookRotation(lookPoint - transform.position);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, blend);
        }

        private void ReadLookInput()
        {
            if (Input.GetMouseButton(1))
            {
                yaw += Input.GetAxis("Mouse X") * 3f;
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 2f, minimumPitch, maximumPitch);
            }

            if (Input.touchCount == 0) return;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.position.x < Screen.width * 0.48f) continue;
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touch.fingerId)) continue;
                if (touch.phase != TouchPhase.Moved) continue;

                yaw += touch.deltaPosition.x * touchLookSensitivity;
                pitch = Mathf.Clamp(pitch - touch.deltaPosition.y * touchLookSensitivity, minimumPitch, maximumPitch);
            }
        }

        public void SetTarget(Transform value)
        {
            target = value;
            initialized = false;
        }
    }
}
