using UnityEngine;

namespace ShadowProtocol.Missions
{
    [RequireComponent(typeof(Collider))]
    public sealed class MissionCheckpoint : MonoBehaviour
    {
        private const string HasCheckpointKey = "SP.Checkpoint.HasValue";
        private const string SceneKey = "SP.Checkpoint.Scene";
        private const string PositionXKey = "SP.Checkpoint.PositionX";
        private const string PositionYKey = "SP.Checkpoint.PositionY";
        private const string PositionZKey = "SP.Checkpoint.PositionZ";
        private const string RotationYKey = "SP.Checkpoint.RotationY";

        private static bool hasCheckpoint;
        private static bool checkpointLoaded;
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

            // CharacterController's transform origin is at the feet in this prototype.
            // Store a safe standing height rather than the marker's ground-level position.
            checkpointPosition = transform.position + Vector3.up;
            checkpointRotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            checkpointScene = gameObject.scene.name;
            hasCheckpoint = true;
            checkpointLoaded = true;
            SaveCheckpoint();
            gameObject.SetActive(false);
        }

        public static bool TryGetCheckpoint(string sceneName, out Vector3 position, out Quaternion rotation)
        {
            LoadCheckpointIfNeeded();
            bool valid = hasCheckpoint && checkpointScene == sceneName;
            position = checkpointPosition;
            rotation = checkpointRotation;
            return valid;
        }

        private static void LoadCheckpointIfNeeded()
        {
            if (checkpointLoaded) return;
            checkpointLoaded = true;
            hasCheckpoint = PlayerPrefs.GetInt(HasCheckpointKey, 0) == 1;
            if (!hasCheckpoint) return;

            checkpointScene = PlayerPrefs.GetString(SceneKey, string.Empty);
            checkpointPosition = new Vector3(
                PlayerPrefs.GetFloat(PositionXKey, 0f),
                PlayerPrefs.GetFloat(PositionYKey, 1f),
                PlayerPrefs.GetFloat(PositionZKey, 0f));
            checkpointRotation = Quaternion.Euler(0f, PlayerPrefs.GetFloat(RotationYKey, 0f), 0f);
            if (string.IsNullOrEmpty(checkpointScene))
                hasCheckpoint = false;
        }

        private static void SaveCheckpoint()
        {
            PlayerPrefs.SetInt(HasCheckpointKey, 1);
            PlayerPrefs.SetString(SceneKey, checkpointScene);
            PlayerPrefs.SetFloat(PositionXKey, checkpointPosition.x);
            PlayerPrefs.SetFloat(PositionYKey, checkpointPosition.y);
            PlayerPrefs.SetFloat(PositionZKey, checkpointPosition.z);
            PlayerPrefs.SetFloat(RotationYKey, checkpointRotation.eulerAngles.y);
            PlayerPrefs.Save();
        }
    }
}
