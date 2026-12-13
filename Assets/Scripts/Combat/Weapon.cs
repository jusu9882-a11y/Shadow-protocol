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
        [SerializeField, Range(0f, 8f)] private float hipSpreadDegrees = 2.2f;
        [SerializeField, Range(0f, 5f)] private float aimSpreadDegrees = 0.45f;
        [SerializeField, Range(0f, 5f)] private float movementSpreadDegrees = 1.1f;

        [Header("Secondary Weapon")]
        [SerializeField, Min(1)] private int sidearmDamage = 18;
        [SerializeField, Min(1f)] private float sidearmRange = 45f;
        [SerializeField, Min(0.05f)] private float sidearmRoundsPerSecond = 3.5f;
        [SerializeField, Min(1)] private int sidearmMagazineSize = 8;
        [SerializeField, Min(0.1f)] private float sidearmReloadDuration = 1.35f;
        [SerializeField, Range(0f, 8f)] private float sidearmHipSpreadDegrees = 2.8f;
        [SerializeField, Range(0f, 5f)] private float sidearmAimSpreadDegrees = 0.7f;
        private int primaryAmmo;
        private int sidearmAmmo;
        private bool sidearmEquipped;
        private int primaryDamage, primaryAmmoCapacity;
        private float primaryRange, primaryRoundsPerSecond, primaryReloadDuration;
        private float primaryHipSpreadDegrees, primaryAimSpreadDegrees;

        private WeaponFeedback feedback;
        private float nextShotTime;
        private float reloadFinishTime;
        private int ammunition;

        public event Action<bool> ShotResolved;
        public event Action<Vector3, Vector3> Fired;
        public event Action<int, int> AmmunitionChanged;
        public event Action<bool> ReloadStateChanged;
        public event Action<string, int, int> WeaponChanged;
        public string CurrentWeaponName => sidearmEquipped ? "SIDEARM" : "ASSAULT RIFLE";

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
            primaryAmmo = magazineSize;
            primaryAmmoCapacity = magazineSize;
            primaryDamage = damage;
            primaryRange = range;
            primaryRoundsPerSecond = roundsPerSecond;
            primaryReloadDuration = reloadDuration;
            primaryHipSpreadDegrees = hipSpreadDegrees;
            primaryAimSpreadDegrees = aimSpreadDegrees;
            sidearmAmmo = sidearmMagazineSize;
            feedback = GetComponent<WeaponFeedback>();
            if (aimCamera == null) aimCamera = Camera.main;
        }

        private void Update()
        {
            if (IsReloading && Time.time >= reloadFinishTime)
            {
                ammunition = magazineSize;
                StoreCurrentAmmo();
                IsReloading = false;
                AmmunitionChanged?.Invoke(ammunition, magazineSize);
                ReloadStateChanged?.Invoke(false);
            }

            if (Input.GetKeyDown(KeyCode.Alpha1)) EquipWeapon(false);
            if (Input.GetKeyDown(KeyCode.Alpha2)) EquipWeapon(true);
            if (TouchCombatInput.SwitchWeaponPressed)
            {
                TouchCombatInput.ConsumeWeaponSwitch();
                EquipWeapon(!sidearmEquipped);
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
            AmmunitionChanged?.Invoke(ammunition, magazineSize);

            Ray ray = aimCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            float spread = IsAiming ? aimSpreadDegrees : hipSpreadDegrees;
            ShadowProtocol.Player.PlayerMotor playerMotor = GetComponent<ShadowProtocol.Player.PlayerMotor>();
            bool firingFromCover = playerMotor != null && playerMotor.IsInCover;
            if (firingFromCover) spread *= 0.72f;
            CharacterController movement = GetComponent<CharacterController>();
            if (movement != null)
            {
                Vector3 horizontalVelocity = movement.velocity;
                horizontalVelocity.y = 0f;
                if (horizontalVelocity.sqrMagnitude > 0.25f)
                    spread += firingFromCover ? movementSpreadDegrees * 0.35f : movementSpreadDegrees;
            }
            Vector2 cone = UnityEngine.Random.insideUnitCircle
                * Mathf.Tan(spread * Mathf.Deg2Rad);
            Vector3 shotDirection = (ray.direction + aimCamera.transform.right * cone.x
                + aimCamera.transform.up * cone.y).normalized;
            ray = new Ray(ray.origin, shotDirection);
            bool didHit = Physics.Raycast(ray, out RaycastHit hit, range, hitMask, QueryTriggerInteraction.Ignore);
            Vector3 end = didHit ? hit.point : ray.origin + ray.direction * range;
            Vector3 impactNormal = didHit ? hit.normal : -ray.direction;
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

            if (feedback != null) feedback.PlayShot(ray.origin, end, didHit, impactNormal);
            Fired?.Invoke(ray.origin, end);
            ShotResolved?.Invoke(hitTarget);
            StoreCurrentAmmo();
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
            ReloadStateChanged?.Invoke(true);
        }

        private void OnDisable()
        {
            bool cancelledReload = IsReloading;
            IsReloading = false;
            IsAiming = false;
            reloadFinishTime = 0f;
            TouchCombatInput.Reset();
            if (cancelledReload) ReloadStateChanged?.Invoke(false);
        }

        public void ResetWeapon()
        {
            if (IsReloading) ReloadStateChanged?.Invoke(false);

            sidearmEquipped = false;
            damage = primaryDamage;
            range = primaryRange;
            roundsPerSecond = primaryRoundsPerSecond;
            magazineSize = primaryAmmoCapacity;
            reloadDuration = primaryReloadDuration;
            hipSpreadDegrees = primaryHipSpreadDegrees;
            aimSpreadDegrees = primaryAimSpreadDegrees;

            primaryAmmo = primaryAmmoCapacity;
            sidearmAmmo = sidearmMagazineSize;
            ammunition = primaryAmmo;
            IsReloading = false;
            IsAiming = false;
            nextShotTime = 0f;
            reloadFinishTime = 0f;

            AmmunitionChanged?.Invoke(ammunition, magazineSize);
            WeaponChanged?.Invoke(CurrentWeaponName, ammunition, magazineSize);
            TouchCombatInput.Reset();
        }

        private void StoreCurrentAmmo()
        {
            if (sidearmEquipped) sidearmAmmo = ammunition;
            else primaryAmmo = ammunition;
        }

        public void EquipWeapon(bool useSidearm)
        {
            if (sidearmEquipped == useSidearm || IsReloading) return;
            StoreCurrentAmmo();
            sidearmEquipped = useSidearm;
            if (sidearmEquipped)
            {
                damage = sidearmDamage;
                range = sidearmRange;
                roundsPerSecond = sidearmRoundsPerSecond;
                magazineSize = sidearmMagazineSize;
                reloadDuration = sidearmReloadDuration;
                hipSpreadDegrees = sidearmHipSpreadDegrees;
                aimSpreadDegrees = sidearmAimSpreadDegrees;
                ammunition = sidearmAmmo;
            }
            else
            {
                damage = primaryDamage;
                range = primaryRange;
                roundsPerSecond = primaryRoundsPerSecond;
                magazineSize = primaryAmmoCapacity;
                reloadDuration = primaryReloadDuration;
                hipSpreadDegrees = primaryHipSpreadDegrees;
                aimSpreadDegrees = primaryAimSpreadDegrees;
                ammunition = primaryAmmo;
            }
            IsAiming = false;
            nextShotTime = Time.time + 0.2f;
            AmmunitionChanged?.Invoke(ammunition, magazineSize);
            WeaponChanged?.Invoke(CurrentWeaponName, ammunition, magazineSize);
        }

        public void SetAimCamera(Camera value) => aimCamera = value;
    }
}
