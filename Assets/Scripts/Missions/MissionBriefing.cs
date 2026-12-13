using UnityEngine;
using ShadowProtocol.Player;
using ShadowProtocol.Combat;

namespace ShadowProtocol.Missions
{
    [RequireComponent(typeof(PlayerMotor))]
    public sealed class MissionBriefing : MonoBehaviour
    {
        private PlayerMotor motor;
        private Weapon weapon;
        private bool briefingOpen;
        private float introElapsed;
        private const float IntroDuration = 6f;
        private Camera introCamera;
        private ThirdPersonCamera followCamera;
        private Vector3 introStartPosition;
        private Quaternion introStartRotation;
        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;
        private GUIStyle buttonStyle;

        private void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            weapon = GetComponent<Weapon>();
            introCamera = Camera.main;
            if (introCamera != null)
            {
                followCamera = introCamera.GetComponent<ThirdPersonCamera>();
                if (followCamera != null) followCamera.enabled = false;
                introStartPosition = transform.position + new Vector3(0f, 4.2f, -7f);
                introStartRotation = Quaternion.LookRotation(transform.position + Vector3.up - introStartPosition);
                introCamera.transform.SetPositionAndRotation(introStartPosition, introStartRotation);
            }
            motor.enabled = false;
            if (weapon != null) weapon.enabled = false;
            Time.timeScale = 0f;
        }

        private void Update()
        {
            if (briefingOpen) return;
            introElapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(introElapsed / IntroDuration);
            if (introCamera != null)
            {
                Vector3 start = transform.position + new Vector3(0f, 4.2f, -7f);
                Vector3 middle = transform.position + new Vector3(7f, 3.2f, 8f);
                Vector3 finish = transform.position + new Vector3(0f, 2.35f, -4.7f);
                Vector3 lookStart = transform.position + Vector3.up * 1.1f;
                Vector3 lookMiddle = transform.position + new Vector3(0f, 1.2f, 15f);
                Vector3 lookFinish = transform.position + Vector3.up * 1.35f;

                if (progress < 0.58f)
                {
                    float segment = Mathf.SmoothStep(0f, 1f, progress / 0.58f);
                    introCamera.transform.position = Vector3.Lerp(start, middle, segment);
                    introCamera.transform.rotation = Quaternion.LookRotation(
                        Vector3.Lerp(lookStart, lookMiddle, segment) - introCamera.transform.position);
                }
                else
                {
                    float segment = Mathf.SmoothStep(0f, 1f, (progress - 0.58f) / 0.42f);
                    introCamera.transform.position = Vector3.Lerp(middle, finish, segment);
                    introCamera.transform.rotation = Quaternion.LookRotation(
                        Vector3.Lerp(lookMiddle, lookFinish, segment) - introCamera.transform.position);
                }
            }

            if (progress >= 1f)
            {
                briefingOpen = true;
                if (followCamera != null) followCamera.enabled = true;
            }
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        private void OnGUI()
        {
            if (!briefingOpen)
            {
                EnsureStyles();
                GUI.Label(new Rect(24f, Screen.height - 100f, Screen.width - 48f, 48f),
                    "KAMBARA  //  OPERATION BROKEN ARROW", titleStyle);
                GUI.Label(new Rect(26f, Screen.height - 58f, Screen.width - 52f, 36f),
                    "DOMINION FORCE HAS TAKEN THE OUTSKIRTS", bodyStyle);
                return;
            }
            float width = Mathf.Min(620f, Screen.width - 36f);
            float height = Mathf.Min(390f, Screen.height - 36f);
            Rect panel = new Rect((Screen.width - width) * 0.5f,
                (Screen.height - height) * 0.5f, width, height);
            EnsureStyles();
            GUI.Box(panel, GUIContent.none);
            GUILayout.BeginArea(new Rect(panel.x + 24f, panel.y + 20f,
                panel.width - 48f, panel.height - 40f));
            GUILayout.Label("OPERATION BROKEN ARROW", titleStyle);
            GUILayout.Space(12f);
            GUILayout.Label("KAMBARA  /  OUTSKIRTS", bodyStyle);
            GUILayout.Space(8f);
            GUILayout.Label("A coup has fractured the capital. Dominion Force units are securing the road beyond the city. Your route is compromised, and command traffic points to a hidden network known as SHADOW PROTOCOL.", bodyStyle);
            GUILayout.Space(10f);
            GUILayout.Label("MISSION", titleStyle);
            GUILayout.Label("Eliminate the Dominion Force squad, move through the ruined district, then reach the marked extraction zone.", bodyStyle);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("BEGIN OPERATION", buttonStyle, GUILayout.Height(54f)))
            {
                briefingOpen = false;
                motor.enabled = true;
                if (weapon != null) weapon.enabled = true;
                Time.timeScale = 1f;
            }
            GUILayout.EndArea();
        }

        private void EnsureStyles()
        {
            if (titleStyle != null) return;
            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.Clamp(Screen.width / 34, 18, 28),
                fontStyle = FontStyle.Bold,
                wordWrap = true,
                normal = { textColor = new Color(1f, 0.72f, 0.25f) }
            };
            bodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.Clamp(Screen.width / 72, 14, 20),
                wordWrap = true,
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