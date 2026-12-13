using System.Collections;
using UnityEngine;

namespace ShadowProtocol.Combat
{
    [RequireComponent(typeof(Health))]
    public sealed class DamageFlash : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float flashDuration = 0.09f;
        private Renderer[] renderers;
        private MaterialPropertyBlock block;
        private Health health;
        private Coroutine flashRoutine;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>();
            block = new MaterialPropertyBlock();
            health = GetComponent<Health>();
            health.HealthChanged += OnHealthChanged;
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
            SetFlash(Color.white);
            yield return new WaitForSeconds(flashDuration);
            SetFlash(Color.clear);
            flashRoutine = null;
        }

        private void SetFlash(Color color)
        {
            foreach (Renderer item in renderers)
            {
                if (item == null) continue;
                item.GetPropertyBlock(block);
                block.SetColor(BaseColor, color);
                block.SetColor(ColorId, color);
                item.SetPropertyBlock(block);
            }
        }
    }
}
