using UnityEngine;
using ShadowProtocol.Combat;

namespace ShadowProtocol.Player
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerProceduralAnimator : MonoBehaviour
    {
        [SerializeField] private Color uniformColor = new Color(0.18f, 0.22f, 0.2f);
        [SerializeField] private Color gearColor = new Color(0.09f, 0.11f, 0.1f);
        [SerializeField, Min(0.1f)] private float cycleSpeed = 8f;
        [SerializeField, Min(0f)] private float legSwing = 30f;

        private CharacterController controller;
        private Transform torso, head, leftArm, rightArm, leftLeg, rightLeg;
        private float phase;
        private Weapon weapon;
        private Quaternion leftArmRest;
        private Quaternion rightArmRest;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            weapon = GetComponent<Weapon>();
            Renderer rootRenderer = GetComponent<Renderer>();
            if (rootRenderer != null) rootRenderer.enabled = false;
            BuildRig();
            leftArmRest = leftArm.localRotation;
            rightArmRest = rightArm.localRotation;
        }

        private void Update()
        {
            Vector3 horizontal = controller.velocity;
            horizontal.y = 0f;
            bool moving = horizontal.sqrMagnitude > 0.04f;
            if (moving) phase += Time.deltaTime * cycleSpeed;
            float swing = moving ? Mathf.Sin(phase) * legSwing : 0f;
            bool reloading = weapon != null && weapon.IsReloading;
            bool aiming = weapon != null && weapon.IsAiming;

            leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
            rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);

            Quaternion leftTarget = reloading
                ? Quaternion.Euler(-42f, -18f, -28f) * leftArmRest
                : aiming ? Quaternion.Euler(-8f, 0f, -8f) * leftArmRest
                : Quaternion.Euler(-swing * 0.35f, 0f, 0f) * leftArmRest;
            Quaternion rightTarget = reloading
                ? Quaternion.Euler(-58f, 12f, 32f) * rightArmRest
                : aiming ? Quaternion.Euler(-12f, 0f, 8f) * rightArmRest
                : Quaternion.Euler(-swing * 0.35f, 0f, 0f) * rightArmRest;

            float poseSpeed = reloading ? 9f : 12f;
            leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, leftTarget, Time.deltaTime * poseSpeed);
            rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, rightTarget, Time.deltaTime * poseSpeed);
            torso.localPosition = new Vector3(0f, moving ? Mathf.Abs(Mathf.Sin(phase * 2f)) * 0.025f : 0f, 0f);
            head.localRotation = Quaternion.identity;
        }

        private void BuildRig()
        {
            torso = Part("Combat Jacket", PrimitiveType.Capsule, new Vector3(0f, 0.05f, 0f), new Vector3(0.62f, 0.72f, 0.36f), uniformColor);
            head = Part("Francis - Head", PrimitiveType.Sphere, new Vector3(0f, 1.03f, 0f), new Vector3(0.34f, 0.36f, 0.34f), new Color(0.48f, 0.36f, 0.28f));
            Part("Tactical Vest", PrimitiveType.Cube, new Vector3(0f, 0.08f, 0.18f), new Vector3(0.48f, 0.4f, 0.12f), gearColor, torso);
            leftArm = Part("Left Arm", PrimitiveType.Capsule, new Vector3(-0.39f, 0.15f, 0.02f), new Vector3(0.2f, 0.52f, 0.2f), uniformColor, torso);
            rightArm = Part("Right Arm", PrimitiveType.Capsule, new Vector3(0.39f, 0.15f, 0.02f), new Vector3(0.2f, 0.52f, 0.2f), uniformColor, torso);
            leftLeg = Part("Left Leg", PrimitiveType.Capsule, new Vector3(-0.17f, -0.65f, 0f), new Vector3(0.24f, 0.58f, 0.25f), gearColor, torso);
            rightLeg = Part("Right Leg", PrimitiveType.Capsule, new Vector3(0.17f, -0.65f, 0f), new Vector3(0.24f, 0.58f, 0.25f), gearColor, torso);
            Part("Radio Pack", PrimitiveType.Cube, new Vector3(0f, 0.08f, -0.2f), new Vector3(0.42f, 0.48f, 0.16f), gearColor, torso);
            Part("Combat Boot L", PrimitiveType.Cube, new Vector3(-0.17f, -0.98f, 0.08f), new Vector3(0.25f, 0.16f, 0.38f), gearColor, torso);
            Part("Combat Boot R", PrimitiveType.Cube, new Vector3(0.17f, -0.98f, 0.08f), new Vector3(0.25f, 0.16f, 0.38f), gearColor, torso);
            Transform rifle = Part("Prototype Carbine", PrimitiveType.Cube, new Vector3(0.28f, -0.08f, 0.38f), new Vector3(0.13f, 0.13f, 0.95f), new Color(0.08f, 0.09f, 0.08f), rightArm);
            rifle.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Part("Rifle Handguard", PrimitiveType.Cube, new Vector3(0f, 0f, 0.22f), new Vector3(0.18f, 0.16f, 0.38f), gearColor, rifle);
        }

        private Transform Part(string partName, PrimitiveType shape, Vector3 position, Vector3 scale, Color color, Transform parent = null)
        {
            GameObject part = GameObject.CreatePrimitive(shape);
            part.name = partName;
            part.transform.SetParent(parent != null ? parent : transform, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            Collider col = part.GetComponent<Collider>();
            if (col != null) Destroy(col);
            part.GetComponent<Renderer>().sharedMaterial = MakeMaterial(color);
            return part.transform;
        }

        private static Material MakeMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material material = new Material(shader);
            material.color = color;
            return material;
        }
    }
}
