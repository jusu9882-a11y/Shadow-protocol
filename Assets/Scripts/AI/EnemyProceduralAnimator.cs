using System.Collections;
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
        private Transform rifleMuzzle;
        private Light muzzleFlash;
        private Renderer muzzleFlashRenderer;
        private AudioSource weaponAudio;
        private AudioClip rifleShotClip;
        private LineRenderer shotTracer;
        private Renderer[] bodyRenderers;
        private Color[] originalBodyColors;
        private MaterialPropertyBlock propertyBlock;
        private Coroutine flashRoutine;
        private Coroutine tracerRoutine;
        private float phase;
        private float hitFlashUntil;
        private float hitReactUntil;
        private float hitReactSide;
        private bool dead;

        private void Awake()
        {
            brain = GetComponent<EnemyChaser>();
            health = GetComponent<Health>();
            health.Died += OnDeath;
            health.HealthChanged += OnHealthChanged;
            brain.RangedAttackFired += OnRangedAttack;
            BuildVisualRig();
            bodyRenderers = torso.GetComponentsInChildren<Renderer>();
            originalBodyColors = new Color[bodyRenderers.Length];
            for (int i = 0; i < bodyRenderers.Length; i++)
                originalBodyColors[i] = bodyRenderers[i] != null && bodyRenderers[i].sharedMaterial != null
                    ? bodyRenderers[i].sharedMaterial.color : Color.white;
            propertyBlock = new MaterialPropertyBlock();
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.Died -= OnDeath;
                health.HealthChanged -= OnHealthChanged;
            }
            if (brain != null) brain.RangedAttackFired -= OnRangedAttack;
        }

        private void Update()
        {
            if (dead) return;
            bool moving = brain.IsMoving;
            bool aiming = brain.IsAiming;
            if (moving) phase += Time.deltaTime * walkCycleSpeed;
            float swing = moving ? Mathf.Sin(phase) * walkSwing : 0f;
            float recoil = brain.IsAttacking ? -24f : 0f;
            float hitReact = Time.time < hitReactUntil ? 1f : 0f;
            float reactRoll = hitReactSide * 16f * hitReact;

            leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
            rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation,
                Quaternion.Euler(-swing * 0.65f + recoil, 0f, aiming ? -12f : 0f), Time.deltaTime * 12f);
            rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation,
                Quaternion.Euler(-swing * 0.65f + recoil, 0f, aiming ? 12f : 0f), Time.deltaTime * 12f);
            torso.localPosition = new Vector3(0f, 0.08f + (moving ? Mathf.Abs(Mathf.Sin(phase * 2f)) * 0.035f : 0f), 0f);
            head.localRotation = Quaternion.Euler(aiming ? 5f : 0f, 0f, -reactRoll * 0.35f);
            torso.localRotation = Quaternion.Slerp(torso.localRotation,
                Quaternion.Euler(0f, 0f, reactRoll), Time.deltaTime * 16f);

            if (Time.time >= hitFlashUntil)
                SetHitFlash(false);
        }

        private void BuildVisualRig()
        {
            Renderer rootRenderer = GetComponent<Renderer>();
            if (rootRenderer != null) rootRenderer.enabled = false;

            torso = CreatePart("Torso / Tactical Vest", PrimitiveType.Capsule,
                new Vector3(0f, 0.08f, 0f), new Vector3(0.62f, 0.72f, 0.34f), uniformColor);
            head = CreatePart("Head", PrimitiveType.Sphere,
                new Vector3(0f, 1.02f, 0f), new Vector3(0.34f, 0.34f, 0.34f), new Color(0.48f, 0.37f, 0.29f));
            CreatePart("Chest Rig", PrimitiveType.Cube,
                new Vector3(0f, 0.12f, 0.19f), new Vector3(0.46f, 0.36f, 0.12f), equipmentColor, torso);
            leftArm = CreatePart("Left Arm", PrimitiveType.Capsule,
                new Vector3(-0.39f, 0.18f, 0.02f), new Vector3(0.2f, 0.52f, 0.2f), uniformColor, torso);
            rightArm = CreatePart("Right Arm", PrimitiveType.Capsule,
                new Vector3(0.39f, 0.18f, 0.02f), new Vector3(0.2f, 0.52f, 0.2f), uniformColor, torso);
            leftLeg = CreatePart("Left Leg", PrimitiveType.Capsule,
                new Vector3(-0.17f, -0.66f, 0f), new Vector3(0.24f, 0.58f, 0.25f), equipmentColor, torso);
            rightLeg = CreatePart("Right Leg", PrimitiveType.Capsule,
                new Vector3(0.17f, -0.66f, 0f), new Vector3(0.24f, 0.58f, 0.25f), equipmentColor, torso);
            CreatePart("Helmet", PrimitiveType.Sphere,
                new Vector3(0f, 1.16f, 0f), new Vector3(0.39f, 0.17f, 0.39f), equipmentColor, torso);

            Transform rifle = CreatePart("Scout Assault Rifle", PrimitiveType.Cube,
                new Vector3(0.28f, -0.08f, 0.38f), new Vector3(0.13f, 0.13f, 0.92f), new Color(0.055f, 0.065f, 0.06f), rightArm);
            rifle.localRotation = Quaternion.Euler(0f, 0f, 90f);
            CreatePart("Rifle Handguard", PrimitiveType.Cube,
                new Vector3(0f, 0f, 0.2f), new Vector3(0.18f, 0.16f, 0.34f), equipmentColor, rifle);
            CreatePart("Rifle Stock", PrimitiveType.Cube,
                new Vector3(0f, 0f, -0.34f), new Vector3(0.16f, 0.17f, 0.28f), equipmentColor, rifle);
            rifleMuzzle = new GameObject("Rifle Muzzle").transform;
            rifleMuzzle.SetParent(rifle, false);
            rifleMuzzle.localPosition = new Vector3(0f, 0f, 0.54f);

            GameObject flash = new GameObject("Scout Muzzle Flash");
            flash.transform.SetParent(rifleMuzzle, false);
            muzzleFlash = flash.AddComponent<Light>();
            muzzleFlash.type = LightType.Point;
            muzzleFlash.color = new Color(1f, 0.55f, 0.2f);
            muzzleFlash.range = 3.2f;
            muzzleFlash.intensity = 0f;

            GameObject flashMesh = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flashMesh.name = "Rifle Muzzle Flash Mesh";
            flashMesh.transform.SetParent(rifleMuzzle, false);
            flashMesh.transform.localPosition = new Vector3(0f, 0f, 0.12f);
            flashMesh.transform.localScale = new Vector3(0.13f, 0.13f, 0.3f);
            Collider flashCollider = flashMesh.GetComponent<Collider>();
            if (flashCollider != null) Destroy(flashCollider);
            Material flashMaterial = CreateMaterial(new Color(1f, 0.58f, 0.16f));
            flashMaterial.EnableKeyword("_EMISSION");
            flashMaterial.SetColor("_EmissionColor", new Color(1f, 0.35f, 0.06f) * 2.5f);
            muzzleFlashRenderer = flashMesh.GetComponent<Renderer>();
            muzzleFlashRenderer.sharedMaterial = flashMaterial;
            muzzleFlashRenderer.enabled = false;

            weaponAudio = gameObject.AddComponent<AudioSource>();
            weaponAudio.playOnAwake = false;
            weaponAudio.spatialBlend = 1f;
            weaponAudio.minDistance = 4f;
            weaponAudio.maxDistance = 32f;
            weaponAudio.rolloffMode = AudioRolloffMode.Logarithmic;
            rifleShotClip = CreateRifleShotClip();

            GameObject tracerObject = new GameObject("Scout Shot Tracer");
            tracerObject.transform.SetParent(transform, false);
            shotTracer = tracerObject.AddComponent<LineRenderer>();
            shotTracer.positionCount = 2;
            shotTracer.startWidth = 0.025f;
            shotTracer.endWidth = 0.006f;
            shotTracer.material = new Material(Shader.Find("Sprites/Default"));
            shotTracer.startColor = new Color(1f, 0.72f, 0.32f, 0.9f);
            shotTracer.endColor = new Color(1f, 0.25f, 0.08f, 0.15f);
            shotTracer.enabled = false;
        }

        private Transform CreatePart(string partName, PrimitiveType shape, Vector3 position,
            Vector3 scale, Color color, Transform parent = null)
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

        private void OnRangedAttack(Vector3 targetPoint)
        {
            if (dead || rifleMuzzle == null) return;
            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(FlashMuzzle());
            if (weaponAudio != null && rifleShotClip != null)
            {
                weaponAudio.pitch = Random.Range(0.96f, 1.04f);
                weaponAudio.PlayOneShot(rifleShotClip, 0.72f);
            }
            shotTracer.SetPosition(0, rifleMuzzle.position);
            shotTracer.SetPosition(1, targetPoint);
            shotTracer.enabled = true;
            if (tracerRoutine != null) StopCoroutine(tracerRoutine);
            tracerRoutine = StartCoroutine(HideTracer());
        }

        private IEnumerator FlashMuzzle()
        {
            muzzleFlash.intensity = 3.8f;
            if (muzzleFlashRenderer != null) muzzleFlashRenderer.enabled = true;
            yield return new WaitForSeconds(0.055f);
            muzzleFlash.intensity = 0f;
            if (muzzleFlashRenderer != null) muzzleFlashRenderer.enabled = false;
            flashRoutine = null;
        }

        private IEnumerator HideTracer()
        {
            yield return new WaitForSeconds(0.075f);
            shotTracer.enabled = false;
            tracerRoutine = null;
        }


        private static AudioClip CreateRifleShotClip()
        {
            const int sampleRate = 22050;
            const int sampleCount = 4400;
            float[] samples = new float[sampleCount];
            float noiseSeed = Random.value * 100f;
            for (int i = 0; i < sampleCount; i++)
            {
                float time = i / (float)sampleRate;
                float envelope = Mathf.Exp(-time * 42f);
                float lowBody = Mathf.Sin(2f * Mathf.PI * (92f - 24f * time) * time);
                float crack = Mathf.PerlinNoise(noiseSeed, i * 0.047f) * 2f - 1f;
                float transient = Mathf.Exp(-time * 180f);
                samples[i] = (lowBody * 0.52f + crack * 0.42f + transient * 0.22f)
                    * envelope * 0.82f;
            }

            AudioClip clip = AudioClip.Create("SP_Dominion_Rifle_Shot", sampleCount, 1,
                sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void OnHealthChanged(int current, int maximum)
        {
            if (dead) return;
            hitFlashUntil = Time.time + 0.09f;
            hitReactUntil = Time.time + 0.22f;
            hitReactSide = Random.value < 0.5f ? -1f : 1f;
            SetHitFlash(true);
        }

        private void SetHitFlash(bool active)
        {
            if (bodyRenderers == null || propertyBlock == null) return;
            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                Renderer bodyRenderer = bodyRenderers[i];
                if (bodyRenderer == null) continue;
                bodyRenderer.GetPropertyBlock(propertyBlock);
                Color tint = active ? new Color(1f, 0.28f, 0.22f) : originalBodyColors[i];
                propertyBlock.SetColor("_BaseColor", tint);
                propertyBlock.SetColor("_Color", tint);
                bodyRenderer.SetPropertyBlock(propertyBlock);
            }
        }

        private void OnDeath()
        {
            dead = true;
            if (flashRoutine != null) StopCoroutine(flashRoutine);
            if (tracerRoutine != null) StopCoroutine(tracerRoutine);
            if (muzzleFlash != null) muzzleFlash.intensity = 0f;
            if (muzzleFlashRenderer != null) muzzleFlashRenderer.enabled = false;
            if (weaponAudio != null) weaponAudio.Stop();
            if (shotTracer != null) shotTracer.enabled = false;
            if (torso != null) torso.localRotation = Quaternion.Euler(78f, 0f, 18f);
            if (leftArm != null) leftArm.localRotation = Quaternion.Euler(0f, 0f, -75f);
            if (rightArm != null) rightArm.localRotation = Quaternion.Euler(0f, 0f, 75f);
            if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(0f, 0f, -22f);
            if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(0f, 0f, 22f);
            enabled = false;
        }
    }
}
