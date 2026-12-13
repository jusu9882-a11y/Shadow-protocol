using System;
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
        [SerializeField, Min(0.1f)] private float reloadDuration = 1.65f;
        [SerializeField] private LayerMask hitMask = Physics.DefaultRaycastLayers;

        private WeaponFeedback feedback;
        private float nextShotTime;
        private float reloadFinishTime;
        private int ammunition;

        public event Action<bool> ShotResolved;
        public event Action<Vector3, Vector3> Fired;

        public bool IsAiming { get; private set; }
        public bool IsReloading { get; private set; }
        public int Ammunition => ammunition;
        public int MagazineSize => magazineSize;
        public float ReloadProgress => IsReloading
            ? 1f - Mathf.Clamp01((reloadFinishTime - Time.time) / reloadDuration)
            : 0f;

        private void Awake()
        {
            ammunition = magazineSize;
            feedback = GetComponent<WeaponFeedback>();
            if (aimCamera == null) aimCamera = Camera.main;
        }

        private void Update()
        {
            if (IsReloading && Time.time >= reloadFinishTime)
            {
                ammunition = magazineSize;
                IsReloading = false;
            }

            IsAiming = !IsReloading && (Input.GetMouseButton(1) || TouchCombatInput.AimHeld);

            if (!IsReloading && (Input.GetMouseButton(0) || TouchCombatInput.FireHeld))
                TryFire();

            if (Input.GetKeyDown(KeyCode.R) || TouchCombatInput.ReloadPressed)
                Reload();
        }

        public void TryFire()
        {
            if (IsReloading || Time.time < nextShotTime || ammunition <= 0 || aimCamera == null)
                return;

            nextShotTime = Time.time + 1f / roundsPerSecond;
            ammunition--;

            Ray ray = aimCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            bool didHit = Physics.Raycast(ray, out RaycastHit hit, range, hitMask, QueryTriggerInteraction.Ignore);
            Vector3 end = didHit ? hit.point : ray.origin + ray.direction * range;
            bool hitTarget = false;
            if (didHit)
            {
                Health health = hit.collider.GetComponentInParent<Health>();
                if (health != null && health.transform != transform && !health.transform.IsChildOf(transform))
                {
                    health.ApplyDamage(damage);
                    hitTarget = true;
                }
            }

            if (feedback != null) feedback.PlayShot(ray.origin, end, didHit);
            Fired?.Invoke(ray.origin, end);
            ShotResolved?.Invoke(hitTarget);
            if (ammunition == 0) Reload();
        }

        public void Reload()
        {
            TouchCombatInput.ConsumeReload();
            if (IsReloading || ammunition >= magazineSize)
                return;

            IsAiming = false;
            IsReloading = true;
            reloadFinishTime = Time.time + reloadDuration;
        }

        private void OnDisable()
        {
            IsReloading = false;
            IsAiming = false;
        }

        public void ResetWeapon()
        {
            ammunition = magazineSize;
            nextShotTime = 0f;
            reloadFinishTime = 0f;
            IsReloading = false;
            IsAiming = false;
            TouchCombatInput.Reset();
        }

        public void SetAimCamera(Camera value) => aimCamera = value;
    }
}
