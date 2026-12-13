using UnityEngine;
using UnityEngine.SceneManagement;
using ShadowProtocol.Combat;
using ShadowProtocol.Player;
using ShadowProtocol.Missions;

namespace ShadowProtocol
{
    [RequireComponent(typeof(Health))]
    public sealed class PlayerDeathHandler : MonoBehaviour
    {
        [SerializeField] private PlayerMotor playerMotor;
        [SerializeField] private Weapon weapon;
        private Health health;
        private bool isDead;
        private GUIStyle headingStyle;
        private GUIStyle messageStyle;
        private GUIStyle buttonStyle;
        private CharacterController characterController;

        public bool IsDead => isDead;

        private void Awake()
        {
            health = GetComponent<Health>();
            if (playerMotor == null) playerMotor = GetComponent<PlayerMotor>();
            if (weapon == null) weapon = GetComponent<Weapon>();
            characterController = GetComponent<CharacterController>();
            health.Died += HandleDeath;
        }

        private void OnDestroy()
        {
            if (health != null) health.Died -= HandleDeath;
            Time.timeScale = 1f;
        }

        private void HandleDeath()
        {
            if (isDead) return;
            isDead = true;
            TouchControls.ResetAllInput();
            if (playerMotor != null) playerMotor.enabled = false;
            if (weapon != null) weapon.enabled = false;
            Time.timeScale = 0f;
        }

        private void OnGUI()
        {
            if (!isDead) return;
            EnsureStyles();

            float width = Mathf.Min(520f, Screen.width - 32f);
            float height = 250f;
            Rect panel = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
            GUI.Box(panel, GUIContent.none);

            GUILayout.BeginArea(new Rect(panel.x + 24f, panel.y + 24f, panel.width - 48f, panel.height - 48f));
            GUILayout.Label("YOU WERE ELIMINATED", headingStyle);
            GUILayout.Space(10f);
            bool hasCheckpoint = MissionCheckpoint.TryGetCheckpoint(SceneManager.GetActiveScene().name, out _, out _);
            GUILayout.Label(hasCheckpoint ? "Checkpoint secured. Redeploy and continue the operation." : "The operation has failed. Regroup and try again.", messageStyle);
            GUILayout.FlexibleSpace();
            string actionLabel = hasCheckpoint ? "REDEPLOY AT CHECKPOINT" : "RESTART MISSION";
            if (GUILayout.Button(actionLabel, buttonStyle, GUILayout.Height(54f)))
            {
                if (hasCheckpoint)
                    RedeployAtCheckpoint();
                else
                {
                    Time.timeScale = 1f;
                    Scene activeScene = SceneManager.GetActiveScene();
                    SceneManager.LoadScene(activeScene.name);
                }
            }
            GUILayout.EndArea();
        }

        private void RedeployAtCheckpoint()
        {
            if (!MissionCheckpoint.TryGetCheckpoint(SceneManager.GetActiveScene().name,
                out Vector3 position, out Quaternion rotation))
                return;

            Time.timeScale = 1f;
            TouchControls.ResetAllInput();
            if (characterController != null) characterController.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            health.ResetHealth();
            if (weapon != null) weapon.ResetWeapon();
            if (characterController != null) characterController.enabled = true;
            if (playerMotor != null) playerMotor.enabled = true;
            if (weapon != null) weapon.enabled = true;
            isDead = false;
        }

        private void EnsureStyles()
        {
            if (headingStyle != null) return;
            headingStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.Clamp(Screen.width / 32, 22, 34),
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.9f, 0.2f, 0.16f) }
            };
            messageStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                fontSize = Mathf.Clamp(Screen.width / 75, 15, 21),
                normal = { textColor = Color.white }
            };
            buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = Mathf.Clamp(Screen.width / 65, 16, 23),
                fontStyle = FontStyle.Bold
            };
        }
    }
}
