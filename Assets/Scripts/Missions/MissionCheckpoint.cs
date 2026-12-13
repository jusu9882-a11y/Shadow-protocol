using UnityEngine;

namespace ShadowProtocol.Missions
{
    [RequireComponent(typeof(Collider))]
    public sealed class MissionCheckpoint : MonoBehaviour
    {
        private static bool hasCheckpoint;
        private static Vector3 checkpointPosition;
        private static Quaternion checkpointRotation;
        private static string checkpointScene;

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            checkpointPosition = transform.position;
            checkpointRotation = transform.rotation;
            checkpointScene = gameObject.scene.name;
            hasCheckpoint = true;
            gameObject.SetActive(false);
        }

        public static bool TryGetCheckpoint(string sceneName, out Vector3 position, out Quaternion rotation)
        {
            bool valid = hasCheckpoint && checkpointScene == sceneName;
            position = checkpointPosition;
            rotation = checkpointRotation;
            return valid;
        }
    }
}