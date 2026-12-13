using UnityEngine;
using ShadowProtocol.Combat;

namespace ShadowProtocol.Missions
{
    public sealed class MissionObjective : MonoBehaviour
    {
        [SerializeField] private string missionTitle = "BROKEN ARROW";
        [SerializeField] private string eliminateObjective = "Eliminate the Dominion Force scout";
        [SerializeField] private string extractionObjective = "Reach the extraction point";
        [SerializeField] private Health playerHealth;
        [SerializeField] private Weapon playerWeapon;

        private Health[] enemies = new Health[0];
        private int remainingEnemies;
        private bool extractionReached;
        private bool missionComplete;
        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;
        private GUIStyle completeStyle;
        private GUIStyle panelStyle;

        public bool IsComplete => missionComplete;
        public int RemainingEnemies => remainingEnemies;

        private void Awake()
        {
            if (playerHealth == null) playerHealth = GetComponent<Health>();
            if (playerWeapon == null) playerWeapon = GetComponent<Weapon>();
        }

        private void OnDestroy()
        {
            foreach (Health enemy in enemies)
                if (enemy != null) enemy.Died -= HandleEnemyDied;
        }

        public void RegisterEnemies(Health[] missionEnemies)
        {
            foreach (Health enemy in enemies)
                if (enemy != null) enemy.Died -= HandleEnemyDied;

            enemies = missionEnemies ?? new Health[0];
            remainingEnemies = 0;

            foreach (Health enemy in enemies)
            {
                if (enemy == null || enemy.IsDead) continue;
                remainingEnemies++;
                enemy.Died += HandleEnemyDied;
            }

            CheckMissionState();
        }

        public void NotifyExtractionReached()
        {
            if (missionComplete || remainingEnemies > 0) return;
            extractionReached = true;
            CheckMissionState();
        }

        private void HandleEnemyDied()
        {
            remainingEnemies = Mathf.Max(0, remainingEnemies - 1);
            CheckMissionState();
        }

        private void CheckMissionState()
        {
            if (remainingEnemies == 0 && extractionReached)
                missionComplete = true;
        }

        private void OnGUI()
        {
            EnsureStyles();
            const float margin = 18f;
            float width = Mathf.Min(440f, Screen.width * 0.72f);
            float height = 168f;
            Rect panel = new Rect(margin, margin, width, height);
            GUI.Box(panel, GUIContent.none, panelStyle);

            GUILayout.BeginArea(new Rect(panel.x + 14f, panel.y + 10f, panel.width - 28f, panel.height - 20f));
            GUILayout.Label(missionTitle, titleStyle);
            GUILayout.Space(5f);

            if (missionComplete)
            {
                GUILayout.Label("MISSION COMPLETE", completeStyle);
                GUILayout.Label("Broken Arrow — extraction secured.", bodyStyle);
            }
            else
            {
                string first = remainingEnemies > 0
                    ? eliminateObjective + " (" + remainingEnemies + ")"
                    : "Scout eliminated — objective complete";
                string second = extractionReached
                    ? "Extraction secured"
                    : extractionObjective + (remainingEnemies > 0 ? " (locked)" : "");

                GUILayout.Label((remainingEnemies > 0 ? "[ ] " : "[X] ") + first, bodyStyle);
                GUILayout.Label((extractionReached ? "[X] " : "[ ] ") + second, bodyStyle);
            }

            GUILayout.FlexibleSpace();
            if (playerHealth != null)
                GUILayout.Label("HEALTH  " + playerHealth.CurrentHealth + " / " + playerHealth.MaxHealth, bodyStyle);
            if (playerWeapon != null)
                GUILayout.Label("AMMO  " + playerWeapon.Ammunition + " / " + playerWeapon.MagazineSize, bodyStyle);
            GUILayout.EndArea();
        }

        private void EnsureStyles()
        {
            if (bodyStyle != null) return;

            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.Clamp(Screen.width / 55, 18, 26),
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.95f, 0.72f, 0.25f) }
            };
            bodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.Clamp(Screen.width / 90, 13, 19),
                wordWrap = true,
                normal = { textColor = Color.white }
            };
            completeStyle = new GUIStyle(bodyStyle)
            {
                fontSize = Mathf.Clamp(Screen.width / 65, 16, 23),
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.35f, 0.9f, 0.5f) }
            };
            panelStyle = new GUIStyle(GUI.skin.box);
            panelStyle.normal.background = Texture2D.grayTexture;
        }
    }
}
