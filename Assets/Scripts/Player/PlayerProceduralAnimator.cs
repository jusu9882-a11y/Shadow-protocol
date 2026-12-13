using System.Collections;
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
        [SerializeField, Min(1f)] private float poseSharpness = 13f;
        [SerializeField, Min(0.01f)] private float recoilDistance = 0.09f;

        private CharacterController controller;
        private Transform torso, head, leftArm, rightArm, leftLeg, rightLeg;
        private Transform rifle, magazine, rifleMuzzle;
        private Light muzzleLight;
        private Renderer muzzleFlashRenderer;
        private Weapon weapon;
        private float phase;
        private float recoil;
        private float reloadBlend;
        private Coroutine muzzleRoutine;
        private MaterialPropertyBlock propertyBlock;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            weapon = GetComponent<Weapon>();
            if (weapon != null) weapon.Fired += OnWeaponFired;
            Renderer rootRenderer = GetComponent<Renderer>();
            if (rootRenderer != null) rootRenderer.enabled = false;
            BuildRig();
            propertyBlock = new MaterialPropertyBlock();
        }

        private void OnDestroy()
        {
            if (weapon != null) weapon.Fired -= OnWeaponFired;
        }

        private void Update()
        {
            Vector3 horizontal = controller.velocity;
            horizontal.y = 0f;
            bool moving = horizontal.sqrMagnitude > 0.04f;
            if (moving) phase += Time.deltaTime * cycleSpeed;

            bool reloading = weapon != null && weapon.IsReloading;
            bool aiming = weapon != null && weapon.IsAiming;
            float reloadTarget = reloading ? 1f : 0f;
            reloadBlend = Mathf.MoveTowards(reloadBlend, reloadTarget, Time.deltaTime * 2.8f);
            recoil = Mathf.MoveTowards(recoil, 0f, Time.deltaTime * 3.8f);

            float swing = moving ? Mathf.Sin(phase) * legSwing : 0f;
            leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
            rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);

            // The support arm reaches across the chest to the handguard; the firing arm
            // follows the pistol grip. Both poses blend smoothly into the reload action.
            Quaternion leftWalk = Quaternion.Euler(-swing * 0.35f, 0f, -swing * 0.12f);
            Quaternion rightWalk = Quaternion.Euler(-swing * 0.35f, 0f, swing * 0.12f);
            Quaternion leftAim = Quaternion.Euler(-34f, -12f, -18f);
            Quaternion rightAim = Quaternion.Euler(-18f, 8f, 12f);
            Quaternion leftReload = Quaternion.Euler(-18f, -42f, -52f);
            Quaternion rightReload = Quaternion.Euler(-48f, 24f, 34f);

            Quaternion leftTarget = aiming ? Quaternion.Slerp(leftAim, leftReload, reloadBlend) : leftWalk;
            Quaternion rightTarget = aiming ? Quaternion.Slerp(rightAim, rightReload, reloadBlend) : rightWalk;
            float blend = 1f - Mathf.Exp(-poseSharpness * Time.deltaTime);
            leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, leftTarget, blend);
            rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, rightTarget, blend);

            torso.localPosition = new Vector3(0f,
                (moving ? Mathf.Abs(Mathf.Sin(phase * 2f)) * 0.025f : 0f) - recoil * 0.12f, 0f);
            torso.localRotation = Quaternion.Slerp(torso.localRotation,
                Quaternion.Euler(aiming ? 3f : 0f, 0f, 0f), blend);
            head.localRotation = Quaternion.Slerp(head.localRotation,
                Quaternion.Euler(aiming ? -3f : 0f, 0f, 0f), blend);

            if (rifle != null)
            {
                Vector3 rest = new Vector3(0.22f, 0.12f, 0.4f);
                rifle.localPosition = Vector3.Lerp(rest, rest + Vector3.back * recoilDistance, Mathf.Clamp01(recoil));
                rifle.localRotation = Quaternion.Euler(-recoil * 8f, 0f, 0f);
            }

            if (magazine != null)
                magazine.localPosition = Vector3.Lerp(new Vector3(0f, -0.12f, -0.04f),
                    new Vector3(0f, -0.34f, -0.04f), reloadBlend);
        }

        private void BuildRig()
        {
            torso = Part("Combat Jacket", PrimitiveType.Capsule, new Vector3(0f, 0.05f, 0f),
                new Vector3(0.62f, 0.72f, 0.36f), uniformColor);
            head = Part("Francis - Head", PrimitiveType.Sphere, new Vector3(0f, 1.03f, 0f),
                new Vector3(0.34f, 0.36f, 0.34f), new Color(0.48f, 0.36f, 0.28f));
            Part("Tactical Vest", PrimitiveType.Cube, new Vector3(0f, 0.08f, 0.18f),
                new Vector3(0.48f, 0.4f, 0.12f), gearColor, torso);
            Part("Chest Magazine Pouches", PrimitiveType.Cube, new Vector3(0f, -0.08f, 0.255f),
                new Vector3(0.36f, 0.15f, 0.08f), new Color(0.16f, 0.19f, 0.16f), torso);
            leftArm = Part("Left Arm - Support", PrimitiveType.Capsule, new Vector3(-0.39f, 0.15f, 0.02f),
                new Vector3(0.2f, 0.52f, 0.2f), uniformColor, torso);
            rightArm = Part("Right Arm - Rifle Grip", PrimitiveType.Capsule, new Vector3(0.39f, 0.15f, 0.02f),
                new Vector3(0.2f, 0.52f, 0.2f), uniformColor, torso);
            leftLeg = Part("Left Leg", PrimitiveType.Capsule, new Vector3(-0.17f, -0.65f, 0f),
                new Vector3(0.24f, 0.58f, 0.25f), gearColor, torso);
            rightLeg = Part("Right Leg", PrimitiveType.Capsule, new Vector3(0.17f, -0.65f, 0f),
                new Vector3(0.24f, 0.58f, 0.25f), gearColor, torso);
            Part("Radio Pack", PrimitiveType.Cube, new Vector3(0f, 0.08f, -0.2f),
                new Vector3(0.42f, 0.48f, 0.16f), gearColor, torso);
            Part("Combat Boot L", PrimitiveType.Cube, new Vector3(-0.17f, -0.98f, 0.08f),
                new Vector3(0.25f, 0.16f, 0.38f), gearColor, torso);
            Part("Combat Boot R", PrimitiveType.Cube, new Vector3(0.17f, -0.98f, 0.08f),
                new Vector3(0.25f, 0.16f, 0.38f), gearColor, torso);
            Part("Helmet", PrimitiveType.Sphere, new Vector3(0f, 1.17f, 0f),
                new Vector3(0.39f, 0.17f, 0.39f), gearColor, torso);

            // Rifle is attached to the chest rig, not one arm, so both hands can support it.
            rifle = Part("Francis - Assault Carbine", PrimitiveType.Cube, new Vector3(0.22f, 0.12f, 0.4f),
                new Vector3(0.12f, 0.13f, 0.92f), new Color(0.055f, 0.065f, 0.06f), torso);
            Part("Rifle Handguard", PrimitiveType.Cube, new Vector3(0f, 0f, 0.18f),
                new Vector3(0.17f, 0.15f, 0.36f), gearColor, rifle);
            Part("Rifle Stock", PrimitiveType.Cube, new Vector3(0f, 0f, -0.36f),
                new Vector3(0.15f, 0.17f, 0.24f), gearColor, rifle);
            Part("Rifle Optic", PrimitiveType.Cube, new Vector3(0f, 0.105f, 0.02f),
                new Vector3(0.09f, 0.08f, 0.16f), new Color(0.025f, 0.03f, 0.03f), rifle);
            magazine = Part("Rifle Magazine", PrimitiveType.Cube, new Vector3(0f, -0.12f, -0.04f),
                new Vector3(0.12f, 0.25f, 0.16f), gearColor, rifle);

            rifleMuzzle = new GameObject("Carbine Muzzle").transform;
            rifleMuzzle.SetParent(rifle, false);
            rifleMuzzle.localPosition = new Vector3(0f, 0f, 0.51f);
            GameObject flash = new GameObject("Carbine Muzzle Light");
            flash.transform.SetParent(rifleMuzzle, false);
            muzzleLight = flash.AddComponent<Light>();
            muzzleLight.type = LightType.Point;
            muzzleLight.color = new Color(1f, 0.58f, 0.2f);
            muzzleLight.range = 3.5f;
            muzzleLight.intensity = 0f;

            Transform flashMesh = Part("Carbine Flash Mesh", PrimitiveType.Sphere, new Vector3(0f, 0f, 0.12f),
                new Vector3(0.12f, 0.12f, 0.28f), new Color(1f, 0.55f, 0.12f), rifleMuzzle);
            muzzleFlashRenderer = flashMesh.GetComponent<Renderer>();
            muzzleFlashRenderer.enabled = false;
        }

        private void OnWeaponFired(Vector3 origin, Vector3 end)
        {
            recoil = 1f;
            if (muzzleRoutine != null) StopCoroutine(muzzleRoutine);
            muzzleRoutine = StartCoroutine(ShowMuzzleFlash());
        }

        private IEnumerator ShowMuzzleFlash()
        {
            if (muzzleLight != null) muzzleLight.intensity = 4f;
            if (muzzleFlashRenderer != null) muzzleFlashRenderer.enabled = true;
            yield return new WaitForSeconds(0.05f);
            if (muzzleLight != null) muzzleLight.intensity = 0f;
            if (muzzleFlashRenderer != null) muzzleFlashRenderer.enabled = false;
            muzzleRoutine = null;
        }

        private Transform Part(string partName, PrimitiveType shape, Vector3 position,
            Vector3 scale, Color color, Transform parent = null)
        {
            GameObject part = GameObject.CreatePrimitive(shape);
            part.name = partName;
            part.transform.SetParent(parent != null ? parent : transform, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            Collider col = part.GetComponent<Collider>();
            if (col != null) Destroy(col);
            Renderer renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = MakeMaterial(color);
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
