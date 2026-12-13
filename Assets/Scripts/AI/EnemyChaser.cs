using System;
using UnityEngine;
using ShadowProtocol.Combat;

namespace ShadowProtocol.AI
{
    public enum EnemyCombatState { Patrol, Alert, Pursuit, TakingCover, Flanking, Attacking }

    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(Health))]
    public sealed class EnemyChaser : MonoBehaviour
    {
        private static event Action<EnemyChaser, Transform, Vector3> SquadAlertBroadcast;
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
        [SerializeField, Min(0.2f)] private float obstacleProbeDistance = 1.35f;
        [SerializeField, Min(0.1f)] private float obstacleProbeRadius = 0.32f;
        [SerializeField, Range(15f, 170f)] private float steeringAngle = 65f;

        [Header("Combat")]
        [SerializeField, Min(0f)] private float rangedAttackRange = 9f;
        [SerializeField, Min(0f)] private float meleeAttackRange = 1.6f;
        [SerializeField, Min(0f)] private float attackInterval = 1.2f;
        [SerializeField, Min(1)] private int rangedDamage = 8;
        [SerializeField, Min(1)] private int meleeDamage = 14;
        [SerializeField] private LayerMask lineOfSightMask = Physics.DefaultRaycastLayers;
        [SerializeField, Min(0.5f)] private float alertMemoryDuration = 5f;
        [SerializeField, Min(0.5f)] private float tacticalDecisionInterval = 3f;
        [SerializeField, Min(0.5f)] private float coverSearchRadius = 5f;
        [SerializeField, Min(0.1f)] private float coverArrivalDistance = 0.8f;
        [SerializeField, Range(0f, 12f)] private float rangedAccuracySpread = 3.2f;
        [SerializeField, Min(0f)] private float rangedAimWindup = 0.22f;

        private CharacterController controller;
        private Health health;
        private float nextAttack;
        private float verticalVelocity;
        private int patrolIndex;
        private float attackAnimationUntil;
        private float lastSeenTime = -100f;
        private float nextTacticalDecision;
        private Vector3 lastKnownTargetPosition;
        private Vector3 tacticalDestination;
        private bool hasTacticalDestination;
        private int flankSide = 1;
        private float nextSquadBroadcast;
        private float suppressedUntil;
        private bool isWounded;
        private float coverHoldUntil;
        private bool rangedShotPending;
        private float rangedShotResolveTime;
        private int pendingRangedDamage;


        public EnemyCombatState CombatState { get; private set; } = EnemyCombatState.Patrol;

        public bool IsMoving { get; private set; }
        public bool IsAiming { get; private set; }
        public bool IsAttacking { get; private set; }
        public event Action<Vector3> RangedAttackFired;
        public event Action<float> RangedShotTelegraphed;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            health = GetComponent<Health>();
            health.Died += HandleDeath;
            health.HealthChanged += HandleHealthChanged;
            nextAttack = Time.time + UnityEngine.Random.Range(0.25f, Mathf.Max(0.5f, attackInterval));
            SquadAlertBroadcast += ReceiveSquadAlert;
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.Died -= HandleDeath;
                health.HealthChanged -= HandleHealthChanged;
            }
            SquadAlertBroadcast -= ReceiveSquadAlert;
        }

        private void Update()
        {
            IsMoving = false;
            IsAiming = false;
            IsAttacking = Time.time < attackAnimationUntil;
            if (health.IsDead) return;
            if (Time.time < suppressedUntil) return;

            if (target == null)
            {
                rangedShotPending = false;
                CombatState = EnemyCombatState.Patrol;
                Patrol();
                return;
            }

            Vector3 toTarget = target.position - transform.position;
            toTarget.y = 0f;
            float distance = toTarget.magnitude;
            bool visible = distance <= detectionRange && HasLineOfSight();
            if (!visible) rangedShotPending = false;

            if (visible)
            {
                lastSeenTime = Time.time;
                lastKnownTargetPosition = target.position;
                if (Time.time >= nextSquadBroadcast)
                {
                    nextSquadBroadcast = Time.time + 1.5f;
                    SquadAlertBroadcast?.Invoke(this, target, lastKnownTargetPosition);
                }
                if (CombatState == EnemyCombatState.Patrol)
                    CombatState = EnemyCombatState.Alert;
            }
            else if (Time.time - lastSeenTime > alertMemoryDuration && CombatState != EnemyCombatState.TakingCover)
            {
                CombatState = EnemyCombatState.Patrol;
                hasTacticalDestination = false;
                Patrol();
                return;
            }

            if (CombatState == EnemyCombatState.Flanking && hasTacticalDestination)
            {
                if (Vector3.Distance(transform.position, tacticalDestination) > coverArrivalDistance)
                    MoveToward(tacticalDestination, moveSpeed * 1.1f);
                else
                {
                    hasTacticalDestination = false;
                    CombatState = EnemyCombatState.Attacking;
                }
                return;
            }

            if (Time.time - lastSeenTime > 0.15f && !visible && CombatState != EnemyCombatState.TakingCover)
            {
                CombatState = EnemyCombatState.Alert;
                MoveToward(lastKnownTargetPosition, moveSpeed * 0.85f);
                return;
            }

            if (CombatState == EnemyCombatState.TakingCover && hasTacticalDestination)
            {
                if (Vector3.Distance(transform.position, tacticalDestination) > coverArrivalDistance)
                {
                    MoveToward(tacticalDestination, moveSpeed);
                }
                else
                {
                    Face(toTarget.sqrMagnitude > 0.01f ? toTarget.normalized : transform.forward);
                    if (visible)
                    {
                        IsAiming = true;
                        TryAttack(rangedDamage, true);
                    }

                    if (Time.time >= coverHoldUntil)
                    {
                        flankSide *= -1;
                        ChooseFlankPosition();
                        CombatState = EnemyCombatState.Flanking;
                    }
                }
                return;
            }

            if (distance > 0.05f) Face(toTarget.normalized);
            if (distance <= meleeAttackRange)
            {
                CombatState = EnemyCombatState.Attacking;
                TryAttack(meleeDamage, false);
                return;
            }

            if (distance <= rangedAttackRange && visible)
            {
                if (Time.time >= nextTacticalDecision)
                {
                    nextTacticalDecision = Time.time + tacticalDecisionInterval;
                    bool shouldSeekCover = isWounded || UnityEngine.Random.Range(0, 3) == 0;
                    if (shouldSeekCover && TryChooseCover())
                    {
                        coverHoldUntil = Time.time + (isWounded ? 4f : 2.5f);
                        CombatState = EnemyCombatState.TakingCover;
                    }
                    else
                    {
                        flankSide *= -1;
                        ChooseFlankPosition();
                        CombatState = EnemyCombatState.Flanking;
                    }
                }

                if (CombatState == EnemyCombatState.Flanking && hasTacticalDestination)
                {
                    if (Vector3.Distance(transform.position, tacticalDestination) > coverArrivalDistance)
                        MoveToward(tacticalDestination, moveSpeed * 1.1f);
                    else
                    {
                        hasTacticalDestination = false;
                        CombatState = EnemyCombatState.Attacking;
                    }
                    return;
                }

                CombatState = EnemyCombatState.Attacking;
                IsAiming = true;
                TryAttack(rangedDamage, true);
                return;
            }

            CombatState = EnemyCombatState.Pursuit;
            MoveToward(visible ? target.position : lastKnownTargetPosition, moveSpeed);
        }

        private void ReceiveSquadAlert(EnemyChaser source, Transform alertedTarget, Vector3 position)
        {
            if (source == this || health == null || health.IsDead) return;
            if (target != null && target != alertedTarget) return;
            target = alertedTarget;
            lastKnownTargetPosition = position;
            lastSeenTime = Time.time;
            if (CombatState == EnemyCombatState.Patrol)
                CombatState = EnemyCombatState.Alert;
        }

        private void MoveToward(Vector3 destination, float speed)
        {
            Vector3 offset = destination - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude <= 0.04f) return;
            Vector3 direction = offset.normalized;
            direction = FindNavigableDirection(direction);
            Face(direction);
            Move(direction, speed);
        }

        private bool TryChooseCover()
        {
            Vector3 targetPoint = target.position + Vector3.up;
            Vector3 best = Vector3.zero;
            float bestDistance = float.MaxValue;
            bool found = false;

            for (int i = 0; i < 16; i++)
            {
                float angle = i * Mathf.PI * 2f / 16f;
                Vector3 candidate = transform.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * coverSearchRadius;
                candidate.y = transform.position.y;
                if (Physics.CheckSphere(candidate + Vector3.up * 0.8f, 0.35f, lineOfSightMask, QueryTriggerInteraction.Ignore))
                    continue;

                Vector3 origin = candidate + Vector3.up * 1.2f;
                Vector3 ray = targetPoint - origin;
                if (HasBlockingCover(origin, ray))
                {
                    float distance = (candidate - transform.position).sqrMagnitude;
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        best = candidate;
                        found = true;
                    }
                }
            }

            if (!found) return false;
            tacticalDestination = best;
            hasTacticalDestination = true;
            return true;
        }

        private bool HasBlockingCover(Vector3 origin, Vector3 ray)
        {
            RaycastHit[] hits = Physics.RaycastAll(origin, ray.normalized, ray.magnitude,
                lineOfSightMask, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit hit in hits)
            {
                if (hit.transform == transform || hit.transform.IsChildOf(transform))
                    continue;
                return true;
            }
            return false;
        }

        private void ChooseFlankPosition()
        {
            Vector3 towardTarget = target.position - transform.position;
            towardTarget.y = 0f;
            if (towardTarget.sqrMagnitude < 0.01f) return;
            towardTarget.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, towardTarget) * flankSide;
            tacticalDestination = target.position - towardTarget * 2.5f + side * 3.5f;
            tacticalDestination.y = transform.position.y;
            hasTacticalDestination = true;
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

            Vector3 direction = FindNavigableDirection(offset.normalized);
            Face(direction);
            Move(direction, patrolSpeed);
        }

        private Vector3 FindNavigableDirection(Vector3 desiredDirection)
        {
            desiredDirection.y = 0f;
            if (desiredDirection.sqrMagnitude < 0.001f) return Vector3.zero;
            desiredDirection.Normalize();

            Vector3 origin = transform.position + Vector3.up * Mathf.Max(0.35f, controller.radius);
            if (!IsPathBlocked(origin, desiredDirection))
                return desiredDirection;

            Vector3 bestDirection = Vector3.zero;
            float bestScore = float.NegativeInfinity;
            float[] angles = { steeringAngle, -steeringAngle, steeringAngle * 1.55f,
                -steeringAngle * 1.55f, 150f, -150f, 180f };
            foreach (float angle in angles)
            {
                Vector3 candidate = Quaternion.AngleAxis(angle, Vector3.up) * desiredDirection;
                if (IsPathBlocked(origin, candidate)) continue;

                float score = Vector3.Dot(candidate, desiredDirection);
                Vector3 sideProbe = Quaternion.AngleAxis(angle > 0f ? 25f : -25f,
                    Vector3.up) * candidate;
                if (!IsPathBlocked(origin, sideProbe)) score += 0.12f;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestDirection = candidate;
                }
            }

            return bestDirection.sqrMagnitude > 0.001f ? bestDirection : Vector3.zero;
        }

        private bool IsPathBlocked(Vector3 origin, Vector3 direction)
        {
            float radius = Mathf.Min(obstacleProbeRadius, Mathf.Max(0.1f, controller.radius * 0.85f));
            return Physics.SphereCast(origin, radius, direction, out RaycastHit hit,
                obstacleProbeDistance, lineOfSightMask, QueryTriggerInteraction.Ignore)
                && hit.transform != transform && !hit.transform.IsChildOf(transform)
                && (target == null || (hit.transform != target && !hit.transform.IsChildOf(target)));
        }

        private void Move(Vector3 direction, float speed)
        {
            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;
            if (isWounded) speed *= 0.68f;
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
            if (target == null) return;

            if (!ranged)
            {
                if (Time.time < nextAttack) return;
                nextAttack = Time.time + attackInterval;
                attackAnimationUntil = Time.time + 0.24f;
                IsAttacking = true;
                Health meleeTarget = target.GetComponentInParent<Health>();
                if (meleeTarget != null)
                    meleeTarget.ApplyDamage(damage);
                return;
            }

            if (!rangedShotPending)
            {
                if (Time.time < nextAttack) return;
                nextAttack = Time.time + attackInterval;
                pendingRangedDamage = damage;
                rangedShotPending = true;
                rangedShotResolveTime = Time.time + rangedAimWindup;
                RangedShotTelegraphed?.Invoke(rangedAimWindup);
                attackAnimationUntil = rangedShotResolveTime + 0.12f;
                IsAttacking = true;
                return;
            }

            if (Time.time < rangedShotResolveTime) return;
            rangedShotPending = false;
            if (target == null || !HasLineOfSight()) return;

            Vector3 origin = transform.position + Vector3.up * 1.2f;
            Vector3 targetPoint = target.position + Vector3.up * 1f;
            Vector3 baseDirection = (targetPoint - origin).normalized;
            Vector2 spread = UnityEngine.Random.insideUnitCircle
                * Mathf.Tan(rangedAccuracySpread * Mathf.Deg2Rad);
            Vector3 shotDirection = (baseDirection
                + transform.right * spread.x + transform.up * spread.y).normalized;
            float shotDistance = Vector3.Distance(origin, targetPoint) + 1f;

            RaycastHit[] hits = Physics.RaycastAll(origin, shotDirection, shotDistance,
                lineOfSightMask, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (RaycastHit hit in hits)
            {
                if (hit.transform == transform || hit.transform.IsChildOf(transform))
                    continue;

                if (hit.transform == target || hit.transform.IsChildOf(target))
                {
                    Health hitHealth = hit.transform.GetComponentInParent<Health>();
                    if (hitHealth != null)
                        hitHealth.ApplyDamage(pendingRangedDamage);
                }
                targetPoint = hit.point;
                break;
            }

            RangedAttackFired?.Invoke(targetPoint);
        }

        public void SetCombatProfile(float newDetectionRange, float newMoveSpeed,
            float newPatrolSpeed, float newAttackInterval, int newRangedDamage, int newMeleeDamage)
        {
            detectionRange = Mathf.Max(1f, newDetectionRange);
            moveSpeed = Mathf.Max(0f, newMoveSpeed);
            patrolSpeed = Mathf.Max(0f, newPatrolSpeed);
            attackInterval = Mathf.Max(0.1f, newAttackInterval);
            rangedDamage = Mathf.Max(1, newRangedDamage);
            meleeDamage = Mathf.Max(1, newMeleeDamage);
        }

        public void SetTarget(Transform value) => target = value;

        public void SetPatrolPoints(Transform[] points)
        {
            patrolPoints = points ?? new Transform[0];
            patrolIndex = 0;
        }

        private void HandleHealthChanged(int current, int maximum)
        {
            if (maximum <= 0 || current <= 0) return;
            suppressedUntil = Mathf.Max(suppressedUntil, Time.time + 0.18f);
            isWounded = current <= Mathf.CeilToInt(maximum * 0.35f);
        }

        private void HandleDeath()
        {
            rangedShotPending = false;
            if (controller != null) controller.enabled = false;
            enabled = false;
        }
    }
}
