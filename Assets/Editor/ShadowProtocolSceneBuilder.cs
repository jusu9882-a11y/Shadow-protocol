using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using ShadowProtocol.AI;
using ShadowProtocol.Combat;
using ShadowProtocol.Player;
using ShadowProtocol.Missions;

namespace ShadowProtocol.Editor
{
    public static class ShadowProtocolSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/BrokenArrow_Prototype.unity";

        [MenuItem("SHADOW PROTOCOL/Build Broken Arrow Prototype Scene")]
        public static void BuildPrototypeScene()
        {
            EnsureFolder("Assets/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Kambara Test Ground";
            ground.transform.localScale = new Vector3(8f, 1f, 8f);
            ground.GetComponent<Renderer>().sharedMaterial = CreateMaterial(new Color(0.22f, 0.27f, 0.22f));

            CreateCover(new Vector3(0f, 0.75f, 7f), new Vector3(5f, 1.5f, 1f));
            CreateCover(new Vector3(-6f, 0.75f, 12f), new Vector3(1f, 1.5f, 5f));
            CreateCover(new Vector3(6f, 0.75f, 16f), new Vector3(1f, 1.5f, 5f));

            GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Francis Jusu - Player";
            player.tag = "Player";
            player.transform.position = new Vector3(0f, 1f, 0f);
            Object.DestroyImmediate(player.GetComponent<CapsuleCollider>());
            CharacterController playerController = player.AddComponent<CharacterController>();
            playerController.height = 2f;
            playerController.radius = 0.38f;
            playerController.center = Vector3.zero;
            player.AddComponent<PlayerMotor>();
            Health playerHealth = player.AddComponent<Health>();
            Weapon playerWeapon = player.AddComponent<Weapon>();\n            player.AddComponent<WeaponFeedback>();
            player.AddComponent<TouchControls>();
            player.AddComponent<ShadowProtocol.MobilePerformanceSettings>();
            MissionObjective mission = player.AddComponent<MissionObjective>();
            player.AddComponent<ShadowProtocol.PlayerDeathHandler>();

            GameObject cameraObject = new GameObject("Third Person Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 65f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 250f;
            cameraObject.AddComponent<AudioListener>();
            ThirdPersonCamera follow = cameraObject.AddComponent<ThirdPersonCamera>();
            follow.SetTarget(player.transform);
            player.GetComponent<PlayerMotor>().SetCamera(cameraObject.transform);
            playerWeapon.SetAimCamera(camera);

            GameObject enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            enemy.name = "Dominion Force - Scout";
            enemy.transform.position = new Vector3(3f, 1f, 12f);
            Object.DestroyImmediate(enemy.GetComponent<CapsuleCollider>());
            CharacterController enemyController = enemy.AddComponent<CharacterController>();
            enemyController.height = 2f;
            enemyController.radius = 0.42f;
            enemyController.center = Vector3.zero;
            Health enemyHealth = enemy.AddComponent<Health>();\n            enemy.AddComponent<DamageFlash>();
            EnemyChaser ai = enemy.AddComponent<EnemyChaser>();
            ai.SetTarget(player.transform);
            GameObject patrolA = new GameObject("Scout Patrol Point A");
            patrolA.transform.position = new Vector3(3f, 1f, 12f);
            GameObject patrolB = new GameObject("Scout Patrol Point B");
            patrolB.transform.position = new Vector3(-4f, 1f, 17f);
            ai.SetPatrolPoints(new[] { patrolA.transform, patrolB.transform });
            enemy.GetComponent<Renderer>().sharedMaterial = CreateMaterial(new Color(0.35f, 0.12f, 0.1f));
            mission.RegisterEnemies(new[] { enemyHealth });

            GameObject extraction = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            extraction.name = "Broken Arrow - Extraction Zone";
            extraction.transform.position = new Vector3(0f, 0.15f, 25f);
            extraction.transform.localScale = new Vector3(3f, 0.15f, 3f);
            extraction.GetComponent<Renderer>().sharedMaterial = CreateMaterial(new Color(0.12f, 0.48f, 0.3f));
            Object.DestroyImmediate(extraction.GetComponent<Collider>());
            BoxCollider extractionCollider = extraction.AddComponent<BoxCollider>();
            extractionCollider.isTrigger = true;
            extractionCollider.size = new Vector3(1f, 4f, 1f);
            ExtractionZone zone = extraction.AddComponent<ExtractionZone>();
            zone.SetMission(mission);

            GameObject lightObject = new GameObject("Directional Light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            lightObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            RenderSettings.ambientLight = new Color(0.48f, 0.5f, 0.52f);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            Selection.activeGameObject = player;
            Debug.Log("SHADOW PROTOCOL: Broken Arrow mission scene created. Eliminate the scout, then reach the green extraction zone.");
        }

        private static void CreateCover(Vector3 position, Vector3 scale)
        {
            GameObject cover = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cover.name = "Concrete Cover";
            cover.transform.position = position;
            cover.transform.localScale = scale;
            cover.GetComponent<Renderer>().sharedMaterial = CreateMaterial(new Color(0.32f, 0.34f, 0.35f));
        }

        private static Material CreateMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material material = new Material(shader);
            material.color = color;
            return material;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
            string folder = System.IO.Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder);
        }
    }
}
