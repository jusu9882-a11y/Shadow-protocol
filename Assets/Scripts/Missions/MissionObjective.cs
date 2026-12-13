using UnityEngine;
using UnityEngine.SceneManagement;
using ShadowProtocol.Combat;
using ShadowProtocol.AI;
using ShadowProtocol.Player;

namespace ShadowProtocol.Missions
{
    public sealed class MissionObjective : MonoBehaviour
    {
        [SerializeField] private string missionTitle = "BROKEN ARROW";
        [SerializeField] private string eliminateObjective = "Eliminate Dominion Force";
        [SerializeField] private string extractionObjective = "Reach the extraction point";
        [SerializeField] private Health playerHealth;
        [SerializeField] private Weapon playerWeapon;
        [SerializeField] private Color enemyIndicatorColor = new Color(1f, 0.25f, 0.18f, 0.95f);
        [SerializeField] private Color objectiveColor = new Color(0.25f, 0.9f, 0.55f, 0.95f);

        private Health[] enemies = new Health[0];
        private int remainingEnemies;
        private int shotsFired;
        private int confirmedHits;
        private int enemiesEliminated;
        private bool extractionReached;
        private bool missionComplete;
        private Transform extractionTarget;
        private Camera gameplayCamera;
        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;
        private GUIStyle smallStyle;
        private GUIStyle completeStyle;
        private GUIStyle panelStyle;
        private GUIStyle completionButtonStyle;
        private float completionStartedAt = -1f;
        private const float CompletionCinematicDuration = 4.2f;
        private ThirdPersonCamera followCamera;
        private Transform completionFocus;
        private Vector3 completionCameraOffset;
        private Texture2D panelTexture;
        private Texture2D whiteTexture;
        private float hitMarkerUntil;
        private float damageFlashUntil;
        private float incomingFireUntil;
        private int previousHealth;
        private bool isPaused;
        private PlayerMotor playerMotor;

        public bool IsComplete => missionComplete;
        public int RemainingEnemies => remainingEnemies;

        private void Awake()
        {
            if (playerHealth == null) playerHealth = GetComponent<Health>();
            playerMotor = GetComponent<PlayerMotor>();
            if (playerWeapon == null) playerWeapon = GetComponent<Weapon>();
            gameplayCamera = Camera.main;
            if (gameplayCamera != null)
                followCamera = gameplayCamera.GetComponent<ThirdPersonCamera>();
            if (playerWeapon != null) playerWeapon.ShotResolved += HandleShotResolved;
            if (playerHealth != null)
            {
                previousHealth = playerHealth.CurrentHealth;
                playerHealth.HealthChanged += HandlePlayerHealthChanged;
            }
        }

        private void OnDestroy()
        {
            if (playerWeapon != null) playerWeapon.ShotResolved -= HandleShotResolved;
            if (playerHealth != null) playerHealth.HealthChanged -= HandlePlayerHealthChanged;
            foreach (Health enemy in enemies)
            {
                if (enemy == null) continue;
                enemy.Died -= HandleEnemyDied;
                EnemyChaser brain = enemy.GetComponent<EnemyChaser>();
                if (brain != null) brain.RangedShotTelegraphed -= HandleEnemyShotTelegraphed;
            }
            if (panelTexture != null) Destroy(panelTexture);
            if (whiteTexture != null) Destroy(whiteTexture);
            if (missionComplete || isPaused) Time.timeScale = 1f;
            if (isPaused)
            {
                if (playerMotor != null) playerMotor.enabled = true;
                if (playerWeapon != null) playerWeapon.enabled = true;
            }
            if (followCamera != null) followCamera.enabled = true;
        }

        public void RegisterEnemies(Health[] missionEnemies)
        {
            foreach (Health enemy in enemies)
            {
                if (enemy == null) continue;
                enemy.Died -= HandleEnemyDied;
                EnemyChaser oldBrain = enemy.GetComponent<EnemyChaser>();
                if (oldBrain != null) oldBrain.RangedShotTelegraphed -= HandleEnemyShotTelegraphed;
            }

            enemies = missionEnemies ?? new Health[0];
            remainingEnemies = 0;
            foreach (Health enemy in enemies)
            {
                if (enemy == null || enemy.IsDead) continue;
                remainingEnemies++;
                enemy.Died += HandleEnemyDied;
                EnemyChaser brain = enemy.GetComponent<EnemyChaser>();
                if (brain != null) brain.RangedShotTelegraphed += HandleEnemyShotTelegraphed;
            }
            CheckMissionState();
        }

        public void SetExtractionTarget(Transform target) => extractionTarget = target;

        public bool NotifyExtractionReached()
        {
            if (missionComplete || remainingEnemies > 0) return false;
            extractionReached = true;
            CheckMissionState();
            return true;
        }

        private void HandleShotResolved(bool hit)
        {
            shotsFired++;
            if (hit)
            {
                confirmedHits++;
                hitMarkerUntil = Time.unscaledTime + 0.16f;
            }
        }

        private void HandlePlayerHealthChanged(int current, int maximum)
        {
            if (current < previousHealth) damageFlashUntil = Time.unscaledTime + 0.22f;
            previousHealth = current;
        }

        private void HandleEnemyShotTelegraphed(float windup)
        {
            if (!missionComplete && !isPaused)
                incomingFireUntil = Mathf.Max(incomingFireUntil, Time.unscaledTime + Mathf.Max(0.05f, windup));
        }

        private void HandleEnemyDied()
        {
            remainingEnemies = Mathf.Max(0, remainingEnemies - 1);
            enemiesEliminated++;
            CheckMissionState();
        }

        private void CheckMissionState()
        {
            if (remainingEnemies == 0 && extractionReached && !missionComplete)
            {
                missionComplete = true;
                completionStartedAt = Time.unscaledTime;
                completionFocus = playerHealth != null ? playerHealth.transform : transform;
                if (gameplayCamera == null) gameplayCamera = Camera.main;
                if (gameplayCamera != null)
                {
                    completionCameraOffset = gameplayCamera.transform.position - completionFocus.position;
                    if (completionCameraOffset.sqrMagnitude < 0.1f)
                        completionCameraOffset = new Vector3(0f, 2.8f, -5.5f);
                    if (followCamera == null) followCamera = gameplayCamera.GetComponent<ThirdPersonCamera>();
                    if (followCamera != null) followCamera.enabled = false;
                }
                Time.timeScale = 0f;
            }
        }

        private void Update()
        {
            if (!missionComplete && Input.GetKeyDown(KeyCode.Escape))
            {
                if (isPaused) ResumeGame();
                else PauseGame();
            }
            if (isPaused) return;
            if (!missionComplete || gameplayCamera == null || completionFocus == null) return;

            float elapsed = Mathf.Clamp(Time.unscaledTime - completionStartedAt, 0f, CompletionCinematicDuration);
            float progress = Mathf.Clamp01(elapsed / CompletionCinematicDuration);
            float eased = progress * progress * (3f - 2f * progress);
            Quaternion orbit = Quaternion.Euler(0f, 34f * eased, 0f);
            Vector3 offset = orbit * completionCameraOffset;
            offset += Vector3.up * (0.35f * Mathf.Sin(progress * Mathf.PI));
            gameplayCamera.transform.position = completionFocus.position + offset;
            Vector3 lookPoint = completionFocus.position + Vector3.up * 1.45f;
            gameplayCamera.transform.rotation = Quaternion.LookRotation(lookPoint - gameplayCamera.transform.position);
        }

        private void OnGUI()
        {
            EnsureStyles();
            float scale = Mathf.Clamp(Screen.width / 960f, 0.65f, 1.8f);
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

            float logicalWidth = Screen.width / scale;
            float logicalHeight = Screen.height / scale;
            DrawMissionPanel();
            DrawEnemyIndicators(logicalWidth, logicalHeight);
            DrawExtractionMarker(logicalWidth, logicalHeight);
            DrawCombatStatus(logicalWidth, logicalHeight);
            DrawReticle(logicalWidth, logicalHeight);
            DrawDamageFeedback(logicalWidth, logicalHeight);
            DrawIncomingFireWarning(logicalWidth, logicalHeight);
            DrawPauseControls(logicalWidth, logicalHeight);
            DrawMissionCompletion(logicalWidth, logicalHeight);

            GUI.matrix = previousMatrix;
        }

        private void DrawMissionPanel()
        {
            Rect panel = new Rect(16f, 16f, 390f, 146f);
            GUI.Box(panel, GUIContent.none, panelStyle);
            GUILayout.BeginArea(new Rect(panel.x + 14f, panel.y + 9f, panel.width - 28f, panel.height - 18f));
            GUILayout.Label(missionTitle, titleStyle);
            GUILayout.Space(3f);

            if (missionComplete)
            {
                GUILayout.Label("MISSION COMPLETE", completeStyle);
                GUILayout.Label("Extraction secured. Area is clear.", bodyStyle);
            }
            else
            {
                string first = remainingEnemies > 0
                    ? eliminateObjective + "  [" + remainingEnemies + "]"
                    : "Squad eliminated — complete";
                string second = extractionReached ? "Extraction secured" :
                    extractionObjective + (remainingEnemies > 0 ? "  [LOCKED]" : "");
                GUILayout.Label((remainingEnemies > 0 ? "◯  " : "✓  ") + first, bodyStyle);
                GUILayout.Label((extractionReached ? "✓  " : "◯  ") + second, bodyStyle);
            }
            GUILayout.EndArea();
        }


        private void PauseGame()
        {
            if (missionComplete || isPaused) return;
            isPaused = true;
            Time.timeScale = 0f;
            if (playerMotor != null) playerMotor.enabled = false;
            if (playerWeapon != null) playerWeapon.enabled = false;
            if (followCamera != null) followCamera.enabled = false;
        }

        private void ResumeGame()
        {
            if (!isPaused) return;
            isPaused = false;
            Time.timeScale = 1f;
            if (playerMotor != null) playerMotor.enabled = true;
            if (playerWeapon != null) playerWeapon.enabled = true;
            if (followCamera != null) followCamera.enabled = true;
        }

        private void DrawPauseControls(float width, float height)
        {
            if (missionComplete) return;

            Rect pauseButton = new Rect(width - 104f, 102f, 88f, 34f);
            if (!isPaused)
            {
                if (GUI.Button(pauseButton, "PAUSE", completionButtonStyle))
                    PauseGame();
                return;
            }

            Color previous = GUI.color;
            GUI.color = new Color(0.005f, 0.012f, 0.02f, 0.88f);
            GUI.DrawTexture(new Rect(0f, 0f, width, height), whiteTexture);
            GUI.color = previous;

            float panelWidth = Mathf.Min(420f, width - 36f);
            float panelHeight = 230f;
            Rect panel = new Rect((width - panelWidth) * 0.5f, (height - panelHeight) * 0.5f,
                panelWidth, panelHeight);
            GUI.Box(panel, GUIContent.none, panelStyle);
            GUILayout.BeginArea(new Rect(panel.x + 28f, panel.y + 22f, panel.width - 56f, panel.height - 44f));
            GUILayout.Label("OPERATION PAUSED", completeStyle, GUILayout.Height(42f));
            GUILayout.Space(12f);
            if (GUILayout.Button("RESUME", completionButtonStyle, GUILayout.Height(48f)))
                ResumeGame();
            GUILayout.Space(8f);
            if (GUILayout.Button("RESTART OPERATION", completionButtonStyle, GUILayout.Height(42f)))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
            GUILayout.EndArea();
        }

        private void DrawMissionCompletion(float width, float height)
        {
            if (!missionComplete) return;

            float elapsed = Mathf.Max(0f, Time.unscaledTime - completionStartedAt);
            float fade = Mathf.Clamp01((elapsed - CompletionCinematicDuration) / 1.1f);
            Color previous = GUI.color;
            GUI.color = new Color(0.015f, 0.025f, 0.035f, 0.88f * fade);
            GUI.DrawTexture(new Rect(0f, 0f, width, height), whiteTexture);
            GUI.color = previous;

            if (elapsed < CompletionCinematicDuration) return;

            float panelWidth = Mathf.Min(560f, width - 36f);
            float panelHeight = 310f;
            Rect panel = new Rect((width - panelWidth) * 0.5f, (height - panelHeight) * 0.5f,
                panelWidth, panelHeight);
            GUI.Box(panel, GUIContent.none, panelStyle);

            GUIStyle heading = new GUIStyle(completeStyle)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.Clamp(Mathf.RoundToInt(width / 30f), 25, 42)
            };
            GUIStyle detail = new GUIStyle(bodyStyle)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.Clamp(Mathf.RoundToInt(width / 75f), 15, 21)
            };

            GUILayout.BeginArea(new Rect(panel.x + 24f, panel.y + 28f, panel.width - 48f, panel.height - 56f));
            GUILayout.FlexibleSpace();
            GUILayout.Label("OPERATION SECURED", heading, GUILayout.Height(58f));
            GUILayout.Label("BROKEN ARROW", detail, GUILayout.Height(32f));
            GUILayout.Label("Dominion Force neutralised. Extraction confirmed.", detail, GUILayout.Height(38f));
            float accuracy = shotsFired > 0 ? (float)confirmedHits / shotsFired * 100f : 0f;
            GUILayout.Label("HOSTILES: " + enemiesEliminated + "    SHOTS: " + shotsFired +
                "    HIT RATE: " + accuracy.ToString("0") + "%", detail, GUILayout.Height(30f));
            GUILayout.FlexibleSpace();
            GUI.enabled = elapsed >= CompletionCinematicDuration + 1.1f;
            if (GUILayout.Button("REPLAY OPERATION", completionButtonStyle, GUILayout.Height(48f)))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
            GUI.enabled = true;
            GUILayout.EndArea();
            GUI.color = previous;
        }

        private void DrawEnemyIndicators(float width, float height)
        {
            if (gameplayCamera == null) gameplayCamera = Camera.main;
            if (gameplayCamera == null || remainingEnemies <= 0) return;

            foreach (Health enemy in enemies)
            {
                if (enemy == null || enemy.IsDead) continue;
                Vector3 point = gameplayCamera.WorldToScreenPoint(enemy.transform.position + Vector3.up * 2.2f);
                point.x /= Mathf.Clamp(Screen.width / 960f, 0.65f, 1.8f);
                point.y /= Mathf.Clamp(Screen.width / 960f, 0.65f, 1.8f);
                bool behind = point.z < 0f;
                if (behind) point = new Vector3(width - point.x, height - point.y, point.z);
                float x = Mathf.Clamp(point.x, 28f, width - 28f);
                float y = Mathf.Clamp(height - point.y, 34f, height - 34f);
                bool offscreen = behind || point.x < 0f || point.x > width || point.y < 0f || point.y > height;
                float distance = Vector3.Distance(gameplayCamera.transform.position, enemy.transform.position);
                Rect marker = new Rect(x - 13f, y - 13f, 26f, 26f);
                DrawSolidRect(marker, enemyIndicatorColor);
                string distanceLabel = Mathf.RoundToInt(distance) + "m";
                GUI.Label(new Rect(x - 48f, y + 15f, 96f, 24f),
                    (offscreen ? "HOSTILE ◇  " : "HOSTILE  ") + distanceLabel, smallStyle);
            }
        }

        private void DrawExtractionMarker(float width, float height)
        {
            if (extractionReached || missionComplete || extractionTarget == null) return;
            if (gameplayCamera == null) gameplayCamera = Camera.main;
            if (gameplayCamera == null) return;

            Vector3 point = gameplayCamera.WorldToScreenPoint(extractionTarget.position + Vector3.up * 1.8f);
            float scale = Mathf.Clamp(Screen.width / 960f, 0.65f, 1.8f);
            point.x /= scale;
            point.y /= scale;
            if (point.z <= 0f) return;
            float x = Mathf.Clamp(point.x, 70f, width - 70f);
            float y = Mathf.Clamp(height - point.y, 50f, height - 50f);
            DrawSolidRect(new Rect(x - 3f, y - 3f, 6f, 6f), objectiveColor);
            float distance = Vector3.Distance(gameplayCamera.transform.position, extractionTarget.position);
            GUI.Label(new Rect(x - 85f, y + 8f, 170f, 28f),
                "EXTRACTION  " + Mathf.RoundToInt(distance) + "m", smallStyle);
        }

        private void DrawCombatStatus(float width, float height)
        {
            Rect status = new Rect(width - 250f, 16f, 234f, 104f);
            GUI.Box(status, GUIContent.none, panelStyle);
            string weaponText = playerWeapon != null ? playerWeapon.CurrentWeaponName : "WEAPON  --";
            string healthText = playerHealth != null
                ? "VITALS  " + playerHealth.CurrentHealth + " / " + playerHealth.MaxHealth : "VITALS  --";
            string ammoText = playerWeapon != null
                ? "AMMO  " + playerWeapon.Ammunition + " / " + playerWeapon.MagazineSize : "AMMO  --";
            GUI.Label(new Rect(status.x + 12f, status.y + 5f, status.width - 24f, 25f), weaponText, smallStyle);
            GUI.Label(new Rect(status.x + 12f, status.y + 33f, status.width - 24f, 27f), healthText, bodyStyle);
            GUI.Label(new Rect(status.x + 12f, status.y + 65f, status.width - 24f, 27f), ammoText, bodyStyle);
        }

        private void DrawReticle(float width, float height)
        {
            float centerX = width * 0.5f;
            float centerY = height * 0.5f;
            float gap = playerWeapon != null && playerWeapon.IsAiming ? 3f : 7f;
            float length = playerWeapon != null && playerWeapon.IsAiming ? 11f : 8f;
            Color previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.88f);
            DrawSolidRect(new Rect(centerX - 1f, centerY - gap - length, 2f, length), GUI.color);
            DrawSolidRect(new Rect(centerX - 1f, centerY + gap, 2f, length), GUI.color);
            DrawSolidRect(new Rect(centerX - gap - length, centerY - 1f, length, 2f), GUI.color);
            DrawSolidRect(new Rect(centerX + gap, centerY - 1f, length, 2f), GUI.color);
            if (Time.unscaledTime < hitMarkerUntil)
            {
                GUI.color = new Color(1f, 0.78f, 0.28f, 1f);
                float d = 8f;
                DrawSolidRect(new Rect(centerX - d, centerY - d, 2f, 6f), GUI.color);
                DrawSolidRect(new Rect(centerX + d - 2f, centerY - d, 2f, 6f), GUI.color);
                DrawSolidRect(new Rect(centerX - d, centerY + d - 6f, 2f, 6f), GUI.color);
                DrawSolidRect(new Rect(centerX + d - 2f, centerY + d - 6f, 2f, 6f), GUI.color);
            }
            GUI.color = previous;
        }

        private void DrawDamageFeedback(float width, float height)
        {
            if (Time.unscaledTime >= damageFlashUntil) return;
            float alpha = Mathf.Clamp01((damageFlashUntil - Time.unscaledTime) / 0.22f) * 0.38f;
            Color previous = GUI.color;
            GUI.color = new Color(0.9f, 0.04f, 0.025f, alpha);
            GUI.DrawTexture(new Rect(0f, 0f, width, 5f), whiteTexture);
            GUI.DrawTexture(new Rect(0f, height - 5f, width, 5f), whiteTexture);
            GUI.DrawTexture(new Rect(0f, 0f, 5f, height), whiteTexture);
            GUI.DrawTexture(new Rect(width - 5f, 0f, 5f, height), whiteTexture);
            GUI.color = previous;
        }

        private void DrawIncomingFireWarning(float width, float height)
        {
            if (Time.unscaledTime >= incomingFireUntil || missionComplete || isPaused) return;
            float alpha = Mathf.Clamp01((incomingFireUntil - Time.unscaledTime) / 0.22f);
            Color previous = GUI.color;
            GUI.color = new Color(1f, 0.24f, 0.12f, alpha);
            GUI.Label(new Rect(width * 0.5f - 110f, height * 0.5f + 42f, 220f, 32f),
                "INCOMING FIRE", completeStyle);
            GUI.color = previous;
        }

        private void DrawSolidRect(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, whiteTexture);
            GUI.color = previous;
        }

        private void EnsureStyles()
        {
            if (bodyStyle != null) return;
            panelTexture = new Texture2D(1, 1);
            panelTexture.SetPixel(0, 0, new Color(0.025f, 0.04f, 0.055f, 0.88f));
            panelTexture.Apply();
            whiteTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            whiteTexture.SetPixel(0, 0, Color.white);
            whiteTexture.Apply();

            panelStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = panelTexture, textColor = Color.white },
                border = new RectOffset(8, 8, 8, 8)
            };
            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 0.72f, 0.25f) }
            };
            bodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 17,
                wordWrap = true,
                normal = { textColor = Color.white }
            };
            smallStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };
            completionButtonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold
            };
            completeStyle = new GUIStyle(bodyStyle)
            {
                fontSize = 20,
                fontStyle = FontStyle.Bold,
                normal = { textColor = objectiveColor }
            };
        }
    }
}