using System.Collections;
using UnityEngine;

namespace ShadowProtocol.Combat
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class WeaponFeedback : MonoBehaviour
    {
        [SerializeField, Min(0.02f)] private float tracerDuration = 0.07f;
        [SerializeField, Min(0.01f)] private float impactLifetime = 0.12f;

        private LineRenderer tracer;
        private AudioSource audioSource;
        private AudioClip shotClip;
        private Coroutine tracerRoutine;
        private Light muzzleFlash;
        private Coroutine muzzleRoutine;
        private ParticleSystem impactParticles;
        private Material impactMaterial;

        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0.15f;
            GameObject flashObject = new GameObject("Weapon Muzzle Flash");
            flashObject.transform.SetParent(transform, false);
            flashObject.transform.localPosition = new Vector3(0.38f, 1.15f, 0.58f);
            muzzleFlash = flashObject.AddComponent<Light>();
            muzzleFlash.type = LightType.Point;
            muzzleFlash.color = new Color(1f, 0.62f, 0.25f);
            muzzleFlash.range = 4f;
            muzzleFlash.intensity = 0f;
            shotClip = CreateShotClip();
            GameObject lineObject = new GameObject("Weapon Tracer");
            lineObject.transform.SetParent(transform, false);
            tracer = lineObject.AddComponent<LineRenderer>();
            tracer.positionCount = 2;
            tracer.startWidth = 0.035f;
            tracer.endWidth = 0.008f;
            tracer.material = new Material(Shader.Find("Sprites/Default"));
            tracer.startColor = new Color(1f, 0.82f, 0.35f, 0.9f);
            tracer.endColor = new Color(1f, 0.3f, 0.08f, 0.1f);
            tracer.enabled = false;

            GameObject particleObject = new GameObject("Weapon Impact Particles");
            particleObject.transform.SetParent(transform, false);
            impactParticles = particleObject.AddComponent<ParticleSystem>();
            var main = impactParticles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.18f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.065f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.82f, 0.42f), new Color(1f, 0.28f, 0.08f));
            main.maxParticles = 24;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = impactParticles.emission;
            emission.enabled = false;
            var shape = impactParticles.shape;
            shape.enabled = false;
            impactMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Sprites/Default"));
            ParticleSystemRenderer particleRenderer = particleObject.GetComponent<ParticleSystemRenderer>();
            particleRenderer.material = impactMaterial;
            impactParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        public void PlayShot(Vector3 start, Vector3 end, bool hit, Vector3 surfaceNormal)
        {
            audioSource.pitch = Random.Range(0.94f, 1.06f);
            audioSource.PlayOneShot(shotClip, 0.55f);
            if (muzzleRoutine != null) StopCoroutine(muzzleRoutine);
            muzzleRoutine = StartCoroutine(FlashMuzzle());
            tracer.SetPosition(0, start);
            tracer.SetPosition(1, end);
            tracer.enabled = true;
            if (tracerRoutine != null) StopCoroutine(tracerRoutine);
            tracerRoutine = StartCoroutine(HideTracer());

            if (hit && impactParticles != null)
            {
                impactParticles.transform.position = end + surfaceNormal * 0.015f;
                impactParticles.transform.rotation = Quaternion.LookRotation(surfaceNormal);
                impactParticles.Clear(true);
                ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams
                {
                    position = impactParticles.transform.position,
                    applyShapeToPosition = false,
                    startColor = new Color(1f, 0.68f, 0.28f, 1f),
                    startLifetime = impactLifetime,
                    startSize = 0.045f
                };
                impactParticles.Emit(emit, 7);
                impactParticles.Play(true);
            }
        }

        private IEnumerator FlashMuzzle()
        {
            muzzleFlash.intensity = 3.5f;
            yield return new WaitForSeconds(0.045f);
            muzzleFlash.intensity = 0f;
            muzzleRoutine = null;
        }

        private IEnumerator HideTracer()
        {
            yield return new WaitForSeconds(tracerDuration);
            tracer.enabled = false;
            tracerRoutine = null;
        }

        private static AudioClip CreateShotClip()
        {
            const int sampleRate = 22050;
            const int sampleCount = 3308;
            float[] samples = new float[sampleCount];
            float seed = Random.value * 100f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)sampleRate;
                float envelope = Mathf.Exp(-t * 48f);
                float body = Mathf.Sin(2f * Mathf.PI * (105f - 35f * t) * t);
                float noise = Mathf.PerlinNoise(seed, i * 0.035f) * 2f - 1f;
                samples[i] = (body * 0.65f + noise * 0.35f) * envelope * 0.7f;
            }
            AudioClip clip = AudioClip.Create("SP_Rifle_Shot", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
