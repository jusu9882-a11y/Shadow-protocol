using UnityEngine;

namespace ShadowProtocol.Combat
{
    public sealed class Weapon : MonoBehaviour
    {
        [SerializeField] private Camera aimCamera;
        [SerializeField, Min(1)] private int damage = 25;
        [SerializeField, Min(1f)] private float range = 80f;
        [SerializeField, Min(0.05f)] private float roundsPerSecond = 5f;
        [SerializeField, Min(1)] private int magazineSize = 12;
        [SerializeField] private LayerMask hitMask = Physics.DefaultRaycastLayers;

        private WeaponFeedback feedback;\n        private float nextShotTime;
        private int ammunition;

        public int Ammunition => ammunition;
        public int MagazineSize => magazineSize;

        private void Awake()
        {
            ammunition = magazineSize;
            if (aimCamera == null) aimCamera = Camera.main;
        }

        private void Update()
        {
            if (Input.GetMouseButton(0) || TouchCombatInput.FireHeld)
                TryFire();
            if (Input.GetKeyDown(KeyCode.R) || TouchCombatInput.ReloadPressed)
                Reload();
        }

        public void TryFire()
        {
            if (Time.time < nextShotTime || ammunition <= 0 || aimCamera == null)
                return;

            nextShotTime = Time.time + 1f / roundsPerSecond;
            ammunition--;

            Ray ray = aimCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (Physics.Raycast(ray, out RaycastHit hit, range, hitMask, QueryTriggerInteraction.Ignore))
            {
                Health health = hit.collider.GetComponentInParent<Health>();
                if (health != null) health.ApplyDamage(damage);
            }
        }

        public void Reload()
        {
            ammunition = magazineSize;
            TouchCombatInput.ConsumeReload();
        }

        public void SetAimCamera(Camera value) => aimCamera = value;
    }
}
