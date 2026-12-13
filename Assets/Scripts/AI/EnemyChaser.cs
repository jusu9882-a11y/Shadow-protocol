using UnityEngine;
using ShadowProtocol.Combat;

namespace ShadowProtocol.AI
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(Health))]
    public sealed class EnemyChaser : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField, Min(0f)] private float moveSpeed = 2.2f;
        [SerializeField, Min(0f)] private float attackRange = 1.6f;
        [SerializeField, Min(0f)] private float attackInterval = 1.2f;
        [SerializeField, Min(1)] private int attackDamage = 8;
        [SerializeField] private float gravity = -18f;

        private CharacterController controller;
        private Health health;
        private float nextAttack;
        private float verticalVelocity;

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
            if (target == null || health.IsDead) return;

            Vector3 toTarget = target.position - transform.position;
            toTarget.y = 0f;
            float distance = toTarget.magnitude;

            if (distance > attackRange && distance > 0.01f)
            {
                Vector3 direction = toTarget / distance;
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation,
                    Quaternion.LookRotation(direction),
                    360f * Time.deltaTime);
                if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
                verticalVelocity += gravity * Time.deltaTime;
                Vector3 velocity = direction * moveSpeed;
                velocity.y = verticalVelocity;
                controller.Move(velocity * Time.deltaTime);
            }
            else if (Time.time >= nextAttack)
            {
                nextAttack = Time.time + attackInterval;
                Health playerHealth = target.GetComponentInParent<Health>();
                if (playerHealth != null) playerHealth.ApplyDamage(attackDamage);
            }
        }

        public void SetTarget(Transform value) => target = value;

        private void HandleDeath()
        {
            controller.enabled = false;
            enabled = false;
        }
    }
}
