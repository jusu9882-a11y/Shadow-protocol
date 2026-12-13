using System;
using UnityEngine;
using ShadowProtocol.Combat;

namespace ShadowProtocol.AI
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(Health))]
    public sealed class EnemyChaser : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;
        [SerializeField, Min(1f)] private float detectionRange = 10f;
        [SerializeField] private Transform[] patrolPoints = new Transform[0];
        [SerializeField, Min(0.1f)] private float waypointReachDistance = 0.7f;

        [Header("Movement")]
        [SerializeField, Min(0f)] private float moveSpeed = 2.2f;
        [SerializeField, Min(0f)] private float patrolSpeed = 1.3f;
        [SerializeField, Min(0f)] private float rotationSpeed = 360f;
        [SerializeField] private float gravity = -18f;

        [Header("Combat")]
        [SerializeField, Min(0f)] private float rangedAttackRange = 9f;
        [SerializeField, Min(0f)] private float meleeAttackRange = 1.6f;
        [SerializeField, Min(0f)] private float attackInterval = 1.2f;
        [SerializeField, Min(1)] private int rangedDamage = 8;
        [SerializeField, Min(1)] private int meleeDamage = 14;
        [SerializeField] private LayerMask lineOfSightMask = Physics.DefaultRaycastLayers;

        private CharacterController controller;
        private Health health;
        private float nextAttack;
        private float verticalVelocity;
        private int patrolIndex;
        private float attackAnimationUntil;

        public bool IsMoving { get; private set; }
        public bool IsAiming { get; private set; }
        public bool IsAttacking { get; private set; }
        public event Action<Vector3> RangedAttackFired;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            health = GetComponent<Health>();
            health.Died += HandleDeath;
        }

        private void OnDestroy()
        {
            if (health != null) health.Died -= HandleDeath;
        }

        private void Update()
        {
            IsMoving = false;
            IsAiming = false;
            IsAttacking = Time.time < attackAnimationUntil;
            if (health.IsDead) return;

            if (target == null)
            {
                Patrol();
                return;
            }

            Vector3 toTarget = target.position - transform.position;
            toTarget.y = 0f;
            float distance = toTarget.magnitude;

            if (distance > detectionRange)
            {
                Patrol();
                return;
            }

            if (distance > 0.05f)
                Face(toTarget.normalized);

            if (distance <= meleeAttackRange)
            {
                TryAttack(meleeDamage, false);
                return;
            }

            if (distance <= rangedAttackRange)
            {
                if (HasLineOfSight())
                {
                    IsAiming = true;
                    TryAttack(rangedDamage, true);
                }
                return;
            }

            Move(toTarget.normalized, moveSpeed);
        }

        private void Patrol()
        {
            if (patrolPoints == null || patrolPoints.Length == 0) return;
            Transform waypoint = patrolPoints[patrolIndex];
            if (waypoint == null) return;

            Vector3 offset = waypoint.position - transform.position;
            offset.y = 0f;
            if (offset.magnitude <= waypointReachDistance)
            {
                patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
                return;
            }

            Vector3 direction = offset.normalized;
            Face(direction);
            Move(direction, patrolSpeed);
        }

        private void Move(Vector3 direction, float speed)
        {
            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;
            Vector3 velocity = direction * speed;
            velocity.y = verticalVelocity;
            controller.Move(velocity * Time.deltaTime);
            IsMoving = direction.sqrMagnitude > 0.001f && speed > 0f;
        }

        private void Face(Vector3 direction)
        {
            if (direction.sqrMagnitude < 0.001f) return;
            Quaternion rotation = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, rotation, rotationSpeed * Time.deltaTime);
        }

        private bool HasLineOfSight()
        {
            Vector3 origin = transform.position + Vector3.up * 1.2f;
            Vector3 destination = target.position + Vector3.up * 1f;
            Vector3 direction = destination - origin;
            float distance = direction.magnitude;
            if (distance <= 0.01f) return true;

            RaycastHit[] hits = Physics.RaycastAll(origin, direction / distance,
                distance, lineOfSightMask, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit hit in hits)
            {
                if (hit.transform == transform || hit.transform.IsChildOf(transform))
                    continue;
                return hit.transform == target || hit.transform.IsChildOf(target);
            }
            return true;
        }

        private void TryAttack(int damage, bool ranged)
        {
            if (Time.time < nextAttack || target == null) return;
            nextAttack = Time.time + attackInterval;
            attackAnimationUntil = Time.time + 0.24f;
            IsAttacking = true;

            Vector3 targetPoint = target.position + Vector3.up * 1f;
            Health targetHealth = target.GetComponentInParent<Health>();
            if (targetHealth != null)
                targetHealth.ApplyDamage(damage);

            if (ranged)
                RangedAttackFired?.Invoke(targetPoint);
        }

        public void SetTarget(Transform value) => target = value;

        public void SetPatrolPoints(Transform[] points)
        {
            patrolPoints = points ?? new Transform[0];
            patrolIndex = 0;
        }

        private void HandleDeath()
        {
            if (controller != null) controller.enabled = false;
            enabled = false;
        }
    }
}
