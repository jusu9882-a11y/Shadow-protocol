using System.Collections;
using UnityEngine;

namespace ShadowProtocol.Combat
{
    [RequireComponent(typeof(Health))]
    public sealed class DamageFlash : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float flashDuration = 0.09f;
        private Renderer[] renderers;
        private Color[] originalColors;
        private MaterialPropertyBlock block;
        private Health health;
        private Coroutine flashRoutine;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private void Awake()
        {
            health = GetComponent<Health>();
            health.HealthChanged += OnHealthChanged;
        }

        private void Start()
        {
            renderers = GetComponentsInChildren<Renderer>();
            originalColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                Material material = renderers[i].sharedMaterial;
                originalColors[i] = material != null && material.HasProperty(BaseColor)
                    ? material.GetColor(BaseColor)
                    : material != null && material.HasProperty(ColorId)
                        ? material.GetColor(ColorId) : Color.white;
            }
            block = new MaterialPropertyBlock();
        }

        private void OnDestroy()
        {
            if (health != null) health.HealthChanged -= OnHealthChanged;
        }

        private void OnHealthChanged(int current, int maximum)
        {
            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(Flash());
        }

        private IEnumerator Flash()
        {
            SetFlash(Color.white, true);
            yield return new WaitForSeconds(flashDuration);
            SetFlash(Color.white, false);
            flashRoutine = null;
        }

        private void SetFlash(Color color, bool active)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer item = renderers[i];
                if (item == null) continue;
                Color value = active ? color : originalColors[i];
                item.GetPropertyBlock(block);
                block.SetColor(BaseColor, value);
                block.SetColor(ColorId, value);
                item.SetPropertyBlock(block);
            }
        }
    }
}
