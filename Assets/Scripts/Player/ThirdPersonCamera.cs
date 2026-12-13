using UnityEngine;

namespace ShadowProtocol.Player
{
    public sealed class ThirdPersonCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 2.2f, -4.5f);
        [SerializeField, Min(0f)] private float followSharpness = 12f;
        [SerializeField, Min(0f)] private float lookHeight = 1.4f;

        private void LateUpdate()
        {
            if (target == null) return;

            Vector3 desired = target.position + target.rotation * offset;
            float blend = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desired, blend);

            Vector3 lookPoint = target.position + Vector3.up * lookHeight;
            Quaternion lookRotation = Quaternion.LookRotation(lookPoint - transform.position);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, blend);
        }

        public void SetTarget(Transform value) => target = value;
    }
}
