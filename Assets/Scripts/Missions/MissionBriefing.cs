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
        private bool briefingOpen = true;
        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;
        private GUIStyle buttonStyle;

        private void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            weapon = GetComponent<Weapon>();
            motor.enabled = false;
            if (weapon != null) weapon.enabled = false;
            Time.timeScale = 0f;
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        private void OnGUI()
        {
            if (!briefingOpen) return;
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