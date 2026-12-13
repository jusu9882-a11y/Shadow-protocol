using UnityEngine;
using ShadowProtocol.Combat;

namespace ShadowProtocol.Player
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float moveSpeed = 4.5f;
        [SerializeField, Min(0f)] private float sprintSpeed = 6.5f;
        [SerializeField, Min(0f)] private float rotationSpeed = 720f;
        [SerializeField] private float gravity = -20f;
        [SerializeField] private Transform cameraTransform;
        [SerializeField, Min(0.1f)] private float crouchSpeed = 2.2f;
        [SerializeField, Min(0.5f)] private float crouchHeight = 1.15f;
        [SerializeField, Min(0.1f)] private float stanceTransitionSpeed = 7f;
        [SerializeField, Min(0f)] private float standClearance = 0.08f;

        private CharacterController controller;
        private float verticalVelocity;
        private float standingHeight;
        private Vector3 standingCenter;
        private float currentHeight;
        private readonly Collider[] standCheckResults = new Collider[12];
        public bool IsCrouching { get; private set; }
        public float StanceBlend => Mathf.InverseLerp(standingHeight, crouchHeight, currentHeight);

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (cameraTransform == null && Camera.main != null)
                cameraTransform = Camera.main.transform;
            standingHeight = controller.height;
            standingCenter = controller.center;
            currentHeight = standingHeight;
        }

        private void Update()
        {
            Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (input.sqrMagnitude < 0.001f) input = TouchControls.Movement;
            input = Vector2.ClampMagnitude(input, 1f);

            Vector3 forward = cameraTransform != null
                ? Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized
                : Vector3.forward;
            Vector3 right = cameraTransform != null
                ? Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized
                : Vector3.right;

            Vector3 move = right * input.x + forward * input.y;
            bool aiming = Input.GetMouseButton(1) || TouchCombatInput.AimHeld;
            bool crouchRequested = Input.GetKey(KeyCode.C) || TouchControls.CrouchHeld;
            IsCrouching = crouchRequested || (IsCrouching && !CanStand());
            float targetHeight = IsCrouching ? Mathf.Min(crouchHeight, standingHeight) : standingHeight;
            currentHeight = Mathf.MoveTowards(currentHeight, targetHeight, stanceTransitionSpeed * Time.deltaTime);
            controller.height = currentHeight;
            controller.center = standingCenter + Vector3.up * ((currentHeight - standingHeight) * 0.5f);
            Vector3 facing = aiming ? forward : move;
            if (facing.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(facing, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
            }

            bool sprinting = !IsCrouching && !aiming && Input.GetKey(KeyCode.LeftShift) && input.y > 0.1f;
            float speed = IsCrouching ? crouchSpeed : sprinting ? sprintSpeed : moveSpeed;
            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;
            Vector3 velocity = move * speed;
            velocity.y = verticalVelocity;
            controller.Move(velocity * Time.deltaTime);
        }

        private bool CanStand()
        {
            float radius = Mathf.Max(0.05f, controller.radius - 0.04f);
            Vector3 bottom = transform.TransformPoint(standingCenter + Vector3.up * (radius + 0.03f));
            Vector3 top = transform.TransformPoint(standingCenter + Vector3.up * (standingHeight - radius));
            top.y = Mathf.Max(top.y, bottom.y + 0.02f);
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, standCheckResults,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider candidate = standCheckResults[i];
                if (candidate != null && candidate != controller &&
                    !candidate.transform.IsChildOf(transform) && candidate.transform != transform)
                    return false;
            }
            return true;
        }

        public void SetCamera(Transform targetCamera) => cameraTransform = targetCamera;
    }
}
