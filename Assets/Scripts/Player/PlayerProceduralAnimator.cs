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
        [SerializeField, Min(0f)] private float sprintThreshold = 5.3f;
        [SerializeField, Min(0.1f)] private float sprintCycleMultiplier = 1.35f;
        [SerializeField, Min(0f)] private float movementLean = 8f;

        private CharacterController controller;
        private Transform torso, head, leftArm, rightArm, leftLeg, rightLeg;
        private Transform rifle, magazine, rifleMuzzle, sidearm, sidearmMuzzle;
        private Light sidearmMuzzleLight;
        private Renderer sidearmFlashRenderer;
        private Light muzzleLight;
        private Renderer muzzleFlashRenderer;
        private Weapon weapon;
        private PlayerMotor motor;
        private float phase;
        private float recoil;
        private float reloadBlend;
        private float aimBlend;
        private Coroutine muzzleRoutine;
        private MaterialPropertyBlock propertyBlock;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            weapon = GetComponent<Weapon>();
            motor = GetComponent<PlayerMotor>();
            if (weapon != null)
            {
                weapon.Fired += OnWeaponFired;
                weapon.WeaponChanged += OnWeaponChanged;
            }
            Renderer rootRenderer = GetComponent<Renderer>();
            if (rootRenderer != null) rootRenderer.enabled = false;
            BuildRig();
            propertyBlock = new MaterialPropertyBlock();
        }

        private void OnDestroy()
        {
            if (weapon != null)
            {
                weapon.Fired -= OnWeaponFired;
                weapon.WeaponChanged -= OnWeaponChanged;
            }
        }

        private void Update()
        {
            Vector3 worldVelocity = controller.velocity;
            Vector3 horizontal = worldVelocity;
            horizontal.y = 0f;
            Vector3 localVelocity = transform.InverseTransformDirection(horizontal);
            float speed = horizontal.magnitude;
            bool moving = speed > 0.2f;
            bool sprinting = moving && speed >= sprintThreshold;
            bool reloading = weapon != null && weapon.IsReloading;
            bool aiming = weapon != null && weapon.IsAiming;
            float crouchBlend = motor != null ? motor.StanceBlend : 0f;
            float coverLean = motor != null && motor.IsInCover ? motor.CoverSideInput : 0f;

            float cycleMultiplier = sprinting ? sprintCycleMultiplier : 1f;
            float gait = Mathf.Clamp01(speed / Mathf.Max(0.1f, sprintThreshold));
            if (moving) phase += Time.deltaTime * cycleSpeed * cycleMultiplier;
            aimBlend = Mathf.MoveTowards(aimBlend, aiming ? 1f : 0f, Time.deltaTime * 5.5f);
            reloadBlend = Mathf.MoveTowards(reloadBlend, reloading ? 1f : 0f, Time.deltaTime * 2.8f);
            recoil = Mathf.MoveTowards(recoil, 0f, Time.deltaTime * 3.8f);

            // Sprinting lengthens the stride; aiming deliberately shortens it for
            // controlled combat movement rather than letting the legs keep a full run cycle.
            float strideScale = Mathf.Lerp(0.55f, sprinting ? 1.2f : 1f, gait);
            strideScale *= Mathf.Lerp(1f, 0.48f, aimBlend);
            strideScale *= Mathf.Lerp(1f, 0.58f, crouchBlend);
            float swing = moving ? Mathf.Sin(phase) * legSwing * strideScale : 0f;
            float crouchBend = crouchBlend * 24f;
            leftLeg.localRotation = Quaternion.Euler(swing + crouchBend, 0f, 0f);
            rightLeg.localRotation = Quaternion.Euler(-swing + crouchBend, 0f, 0f);

            // Arms stay in the weapon-ready pose while moving and blend independently
            // into reload, avoiding the old walk-arm swing during aimed strafing.
            Quaternion leftWalk = Quaternion.Euler(-swing * 0.35f, 0f, -swing * 0.12f);
            Quaternion rightWalk = Quaternion.Euler(-swing * 0.35f, 0f, swing * 0.12f);
            Quaternion leftAim = Quaternion.Euler(-34f, -12f, -18f);
            Quaternion rightAim = Quaternion.Euler(-18f, 8f, 12f);
            Quaternion leftReload = Quaternion.Euler(-18f, -42f, -52f);
            Quaternion rightReload = Quaternion.Euler(-48f, 24f, 34f);

            Quaternion leftCombat = Quaternion.Slerp(leftWalk, leftAim, aimBlend);
            Quaternion rightCombat = Quaternion.Slerp(rightWalk, rightAim, aimBlend);
            Quaternion leftTarget = Quaternion.Slerp(leftCombat, leftReload, reloadBlend);
            Quaternion rightTarget = Quaternion.Slerp(rightCombat, rightReload, reloadBlend);
            float blend = 1f - Mathf.Exp(-poseSharpness * Time.deltaTime);
            leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, leftTarget, blend);
            rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, rightTarget, blend);

            float lateralLean = -localVelocity.x / Mathf.Max(0.1f, sprintThreshold) * movementLean;
            float forwardLean = -Mathf.Clamp01(localVelocity.z / Mathf.Max(0.1f, sprintThreshold)) *
                (sprinting ? movementLean * 1.35f : movementLean * 0.45f);
            float gaitBob = moving ? Mathf.Abs(Mathf.Sin(phase * 2f)) * (sprinting ? 0.045f : 0.025f) : 0f;
            torso.localPosition = new Vector3(0f, gaitBob - recoil * 0.12f - crouchBlend * 0.16f, 0f);
            Quaternion torsoTarget = Quaternion.Euler(
                Mathf.Lerp(forwardLean + crouchBlend * 12f, 3f, aimBlend), 0f,
                lateralLean * (1f - aimBlend * 0.35f) - coverLean * 5f);
            torso.localRotation = Quaternion.Slerp(torso.localRotation, torsoTarget, blend);
            head.localRotation = Quaternion.Slerp(head.localRotation,
                Quaternion.Euler(-aimBlend * 3f, 0f, -lateralLean * 0.25f), blend);

            if (rifle != null)
            {
                Vector3 rest = new Vector3(0.22f, 0.12f, 0.4f);
                Vector3 sprintRest = rest + new Vector3(0f, -0.07f, -0.08f);
                Vector3 carry = Vector3.Lerp(rest, sprintRest, sprinting && aimBlend < 0.1f ? 1f : 0f);
                carry.y -= crouchBlend * 0.08f;
                rifle.localPosition = Vector3.Lerp(carry, carry + Vector3.back * recoilDistance,
                    Mathf.Clamp01(recoil));
                rifle.localRotation = Quaternion.Euler(-recoil * 8f, 0f, 0f);
            }

            if (sidearm != null)
            {
                Vector3 sidearmRest = new Vector3(0.28f, -0.02f, 0.34f);
                sidearm.localPosition = sidearmRest + Vector3.back * recoilDistance * recoil * 0.45f;
                sidearm.localRotation = Quaternion.Euler(-recoil * 5f, 0f, 0f);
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

            sidearm = Part("Francis - Sidearm", PrimitiveType.Cube,
                new Vector3(0.28f, -0.02f, 0.34f), new Vector3(0.11f, 0.16f, 0.32f),
                new Color(0.035f, 0.04f, 0.04f), torso);
            Part("Sidearm Slide", PrimitiveType.Cube, new Vector3(0f, 0.085f, 0.035f),
                new Vector3(0.105f, 0.065f, 0.23f), new Color(0.12f, 0.13f, 0.13f), sidearm);
            Part("Sidearm Magazine", PrimitiveType.Cube, new Vector3(0f, -0.12f, -0.035f),
                new Vector3(0.075f, 0.12f, 0.09f), gearColor, sidearm);
            Part("Sidearm Grip", PrimitiveType.Cube, new Vector3(0f, -0.09f, -0.055f),
                new Vector3(0.09f, 0.13f, 0.11f), gearColor, sidearm);
            sidearmMuzzle = new GameObject("Sidearm Muzzle").transform;
            sidearmMuzzle.SetParent(sidearm, false);
            sidearmMuzzle.localPosition = new Vector3(0f, 0.015f, 0.19f);
            GameObject pistolFlash = new GameObject("Sidearm Muzzle Light");
            pistolFlash.transform.SetParent(sidearmMuzzle, false);
            sidearmMuzzleLight = pistolFlash.AddComponent<Light>();
            sidearmMuzzleLight.type = LightType.Point;
            sidearmMuzzleLight.color = new Color(1f, 0.58f, 0.2f);
            sidearmMuzzleLight.range = 2.4f;
            sidearmMuzzleLight.intensity = 0f;
            Transform pistolFlashMesh = Part("Sidearm Flash Mesh", PrimitiveType.Sphere,
                new Vector3(0f, 0f, 0.075f), new Vector3(0.075f, 0.075f, 0.16f),
                new Color(1f, 0.55f, 0.12f), sidearmMuzzle);
            sidearmFlashRenderer = pistolFlashMesh.GetComponent<Renderer>();
            sidearmFlashRenderer.enabled = false;
            sidearm.gameObject.SetActive(false);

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

        private void OnWeaponChanged(string weaponName, int ammo, int capacity)
        {
            bool usingSidearm = weaponName == "SIDEARM";
            if (rifle != null) rifle.gameObject.SetActive(!usingSidearm);
            if (sidearm != null) sidearm.gameObject.SetActive(usingSidearm);
            if (muzzleLight != null) muzzleLight.intensity = 0f;
            if (muzzleFlashRenderer != null) muzzleFlashRenderer.enabled = false;
            if (sidearmMuzzleLight != null) sidearmMuzzleLight.intensity = 0f;
            if (sidearmFlashRenderer != null) sidearmFlashRenderer.enabled = false;
        }

        private void OnWeaponFired(Vector3 origin, Vector3 end)
        {
            recoil = 1f;
            if (muzzleRoutine != null) StopCoroutine(muzzleRoutine);
            muzzleRoutine = StartCoroutine(ShowMuzzleFlash());
        }

        private IEnumerator ShowMuzzleFlash()
        {
            bool pistolEquipped = sidearm != null && sidearm.gameObject.activeInHierarchy;
            if (muzzleLight != null) muzzleLight.intensity = pistolEquipped ? 0f : 4f;
            if (muzzleFlashRenderer != null) muzzleFlashRenderer.enabled = !pistolEquipped;
            if (sidearmMuzzleLight != null) sidearmMuzzleLight.intensity = pistolEquipped ? 3f : 0f;
            if (sidearmFlashRenderer != null) sidearmFlashRenderer.enabled = pistolEquipped;
            yield return new WaitForSeconds(0.05f);
            if (muzzleLight != null) muzzleLight.intensity = 0f;
            if (muzzleFlashRenderer != null) muzzleFlashRenderer.enabled = false;
            if (sidearmMuzzleLight != null) sidearmMuzzleLight.intensity = 0f;
            if (sidearmFlashRenderer != null) sidearmFlashRenderer.enabled = false;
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
