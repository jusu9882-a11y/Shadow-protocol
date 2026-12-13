using UnityEngine;
using ShadowProtocol.Combat;

namespace ShadowProtocol.AI
{
    [RequireComponent(typeof(EnemyChaser))]
    [RequireComponent(typeof(Health))]
    public sealed class EnemyProceduralAnimator : MonoBehaviour
    {
        [SerializeField] private Color uniformColor = new Color(0.24f, 0.27f, 0.25f);
        [SerializeField] private Color equipmentColor = new Color(0.12f, 0.14f, 0.13f);
        [SerializeField, Min(0.1f)] private float walkCycleSpeed = 7f;
        [SerializeField, Min(0f)] private float walkSwing = 28f;

        private EnemyChaser brain;
        private Health health;
        private Transform torso, head, leftArm, rightArm, leftLeg, rightLeg;
        private float phase;
        private bool dead;

        private void Awake()
        {
            brain = GetComponent<EnemyChaser>();
            health = GetComponent<Health>();
            health.Died += OnDeath;
            BuildVisualRig();
        }

        private void OnDestroy()
        {
            if (health != null) health.Died -= OnDeath;
        }

        private void Update()
        {
            if (dead) return;
            bool moving = brain.IsMoving;
            bool aiming = brain.IsAiming;
            if (moving) phase += Time.deltaTime * walkCycleSpeed;
            float swing = moving ? Mathf.Sin(phase) * walkSwing : 0f;
            leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
            rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            float recoil = brain.IsAttacking ? -24f : 0f;
            leftArm.localRotation = Quaternion.Euler(-swing * 0.65f + recoil, 0f, aiming ? -12f : 0f);
            rightArm.localRotation = Quaternion.Euler(-swing * 0.65f + recoil, 0f, aiming ? 12f : 0f);
            torso.localPosition = new Vector3(0f, 0.08f + (moving ? Mathf.Abs(Mathf.Sin(phase * 2f)) * 0.035f : 0f), 0f);
            head.localRotation = Quaternion.Euler(aiming ? 5f : 0f, 0f, 0f);
        }

        private void BuildVisualRig()
        {
            Renderer rootRenderer = GetComponent<Renderer>();
            if (rootRenderer != null) rootRenderer.enabled = false;
            torso = CreatePart("Torso / Tactical Vest", PrimitiveType.Capsule, new Vector3(0f, 0.08f, 0f), new Vector3(0.62f, 0.72f, 0.34f), uniformColor);
            head = CreatePart("Head", PrimitiveType.Sphere, new Vector3(0f, 1.02f, 0f), new Vector3(0.34f, 0.34f, 0.34f), new Color(0.48f, 0.37f, 0.29f));
            CreatePart("Chest Rig", PrimitiveType.Cube, new Vector3(0f, 0.12f, 0.19f), new Vector3(0.46f, 0.36f, 0.12f), equipmentColor, torso);
            leftArm = CreatePart("Left Arm", PrimitiveType.Capsule, new Vector3(-0.39f, 0.18f, 0.02f), new Vector3(0.2f, 0.52f, 0.2f), uniformColor, torso);
            rightArm = CreatePart("Right Arm", PrimitiveType.Capsule, new Vector3(0.39f, 0.18f, 0.02f), new Vector3(0.2f, 0.52f, 0.2f), uniformColor, torso);
            leftLeg = CreatePart("Left Leg", PrimitiveType.Capsule, new Vector3(-0.17f, -0.66f, 0f), new Vector3(0.24f, 0.58f, 0.25f), equipmentColor, torso);
            rightLeg = CreatePart("Right Leg", PrimitiveType.Capsule, new Vector3(0.17f, -0.66f, 0f), new Vector3(0.24f, 0.58f, 0.25f), equipmentColor, torso);
            CreatePart("Helmet", PrimitiveType.Sphere, new Vector3(0f, 1.16f, 0f), new Vector3(0.39f, 0.17f, 0.39f), equipmentColor, torso);
        }

        private Transform CreatePart(string partName, PrimitiveType shape, Vector3 position, Vector3 scale, Color color, Transform parent = null)
        {
            GameObject part = GameObject.CreatePrimitive(shape);
            part.name = partName;
            part.transform.SetParent(parent != null ? parent : transform, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            Collider partCollider = part.GetComponent<Collider>();
            if (partCollider != null) Destroy(partCollider);
            part.GetComponent<Renderer>().sharedMaterial = CreateMaterial(color);
            return part.transform;
        }

        private static Material CreateMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material material = new Material(shader);
            material.color = color;
            return material;
        }

        private void OnDeath()
        {
            dead = true;
            enabled = false;
            if (torso != null) torso.localRotation = Quaternion.Euler(78f, 0f, 18f);
            if (leftArm != null) leftArm.localRotation = Quaternion.Euler(0f, 0f, -75f);
            if (rightArm != null) rightArm.localRotation = Quaternion.Euler(0f, 0f, 75f);
            if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(0f, 0f, -22f);
            if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(0f, 0f, 22f);
        }
    }
}
