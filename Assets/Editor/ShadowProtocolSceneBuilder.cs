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
            CreateRuinedWall(new Vector3(-10f, 2f, 8f), new Vector3(2f, 4f, 10f), new Color(0.28f, 0.29f, 0.27f));
            CreateRuinedWall(new Vector3(10f, 1.5f, 19f), new Vector3(2f, 3f, 8f), new Color(0.3f, 0.29f, 0.26f));
            CreateBarricade(new Vector3(-3f, 0.55f, 19f), new Vector3(4f, 1.1f, 0.65f));
            CreateBarricade(new Vector3(4f, 0.55f, 23f), new Vector3(3f, 1.1f, 0.65f));
            CreateDebris(new Vector3(-7f, 0.2f, 5f), 7);
            CreateDebris(new Vector3(8f, 0.2f, 10f), 6);
            CreateDebris(new Vector3(-8f, 0.2f, 22f), 5);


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
            player.AddComponent<PlayerProceduralAnimator>();
            Health playerHealth = player.AddComponent<Health>();
            Weapon playerWeapon = player.AddComponent<Weapon>();
            player.AddComponent<WeaponFeedback>();
            player.AddComponent<TouchControls>();
            player.AddComponent<ShadowProtocol.MobilePerformanceSettings>();
            MissionObjective mission = player.AddComponent<MissionObjective>();
            player.AddComponent<MissionBriefing>();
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

            Health[] enemyHealths =
            {
                BuildEnemy("Dominion Force - Scout", new Vector3(3f, 1f, 12f), player.transform,
                    new[] { new Vector3(3f, 1f, 12f), new Vector3(-4f, 1f, 17f) },
                    new Color(0.35f, 0.12f, 0.1f), 14f, 3f, 1.8f, 1.4f, 6, 10),
                BuildEnemy("Dominion Force - Rifleman Alpha", new Vector3(-4f, 1f, 18f), player.transform,
                    new[] { new Vector3(-4f, 1f, 18f), new Vector3(-7f, 1f, 12f) },
                    new Color(0.29f, 0.16f, 0.12f), 12f, 2.2f, 1.3f, 1.2f, 8, 14),
                BuildEnemy("Dominion Force - Rifleman Bravo", new Vector3(5f, 1f, 20f), player.transform,
                    new[] { new Vector3(5f, 1f, 20f), new Vector3(7f, 1f, 14f) },
                    new Color(0.32f, 0.13f, 0.1f), 12f, 2.2f, 1.3f, 1.2f, 8, 14),
                BuildEnemy("Dominion Force - Heavy", new Vector3(-6f, 1f, 25f), player.transform,
                    new[] { new Vector3(-6f, 1f, 25f), new Vector3(-2f, 1f, 22f) },
                    new Color(0.22f, 0.12f, 0.1f), 10f, 1.5f, 0.9f, 1.6f, 13, 20)
            };
            mission.RegisterEnemies(enemyHealths);

            GameObject checkpoint = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            checkpoint.name = "Broken Arrow - Field Checkpoint";
            checkpoint.transform.position = new Vector3(-2.5f, 0.12f, 10f);
            checkpoint.transform.localScale = new Vector3(1.5f, 0.12f, 1.5f);
            checkpoint.GetComponent<Renderer>().sharedMaterial = CreateMaterial(new Color(0.95f, 0.62f, 0.12f));
            Object.DestroyImmediate(checkpoint.GetComponent<Collider>());
            SphereCollider checkpointTrigger = checkpoint.AddComponent<SphereCollider>();
            checkpointTrigger.isTrigger = true;
            checkpointTrigger.radius = 1.8f;
            checkpoint.AddComponent<MissionCheckpoint>();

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
            mission.SetExtractionTarget(extraction.transform);

            GameObject lightObject = new GameObject("Directional Light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            lightObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            RenderSettings.ambientLight = new Color(0.48f, 0.5f, 0.52f);
            CreateBattlefieldAtmosphere();
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            Selection.activeGameObject = player;
            Debug.Log("SHADOW PROTOCOL: Broken Arrow greybox scene created with ruined walls, road barricades, rubble, four-enemy squad combat, mission briefing, checkpoint and extraction.");
        }


        private static void CreateBattlefieldAtmosphere()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.48f, 0.45f, 0.39f);
            RenderSettings.fogDensity = 0.0065f;

            GameObject dustObject = new GameObject("Atmosphere - Low Cost Battlefield Dust");
            dustObject.transform.position = new Vector3(0f, 1.4f, 13f);
            ParticleSystem dust = dustObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule dustMain = dust.main;
            dustMain.loop = true;
            dustMain.playOnAwake = true;
            dustMain.maxParticles = 110;
            dustMain.simulationSpace = ParticleSystemSimulationSpace.World;
            dustMain.startLifetime = new ParticleSystem.MinMaxCurve(16f, 23f);
            dustMain.startSpeed = new ParticleSystem.MinMaxCurve(0.025f, 0.11f);
            dustMain.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.075f);
            dustMain.startColor = new Color(0.72f, 0.65f, 0.52f, 0.22f);
            ParticleSystem.EmissionModule dustEmission = dust.emission;
            dustEmission.rateOverTime = 5.5f;
            ParticleSystem.ShapeModule dustShape = dust.shape;
            dustShape.shapeType = ParticleSystemShapeType.Box;
            dustShape.scale = new Vector3(34f, 2.2f, 34f);
            ParticleSystem.VelocityOverLifetimeModule dustVelocity = dust.velocityOverLifetime;
            dustVelocity.enabled = true;
            dustVelocity.space = ParticleSystemSimulationSpace.World;
            dustVelocity.x = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
            dustVelocity.y = new ParticleSystem.MinMaxCurve(-0.015f, 0.025f);
            dustVelocity.z = new ParticleSystem.MinMaxCurve(-0.035f, 0.035f);
            dust.Play();

            CreateSmokePlume("Atmosphere - Distant Smoke West", new Vector3(-8f, 0.35f, 18f), 0.35f);
            CreateSmokePlume("Atmosphere - Distant Smoke East", new Vector3(8f, 0.35f, 11f), 0.28f);
        }

        private static void CreateSmokePlume(string objectName, Vector3 position, float emissionRate)
        {
            GameObject smokeObject = new GameObject(objectName);
            smokeObject.transform.position = position;
            ParticleSystem smoke = smokeObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = smoke.main;
            main.loop = true;
            main.playOnAwake = true;
            main.maxParticles = 28;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 11f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.12f, 0.24f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.8f);
            main.startColor = new Color(0.22f, 0.22f, 0.2f, 0.26f);
            ParticleSystem.EmissionModule emission = smoke.emission;
            emission.rateOverTime = emissionRate;
            ParticleSystem.ShapeModule shape = smoke.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.28f;
            ParticleSystem.VelocityOverLifetimeModule velocity = smoke.velocityOverLifetime;
            velocity.enabled = true;
            velocity.y = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
            ParticleSystem.ColorOverLifetimeModule color = smoke.colorOverLifetime;
            color.enabled = true;
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(new Color(0.2f, 0.2f, 0.18f), 0f), new GradientColorKey(new Color(0.35f, 0.33f, 0.29f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.24f, 0.18f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;
            smoke.Play();
        }

        private static Health BuildEnemy(string enemyName, Vector3 position, Transform player,
            Vector3[] patrolPositions, Color uniformColor, float detectionRange, float moveSpeed,
            float patrolSpeed, float attackInterval, int rangedDamage, int meleeDamage)
        {
            GameObject enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            enemy.name = enemyName;
            enemy.transform.position = position;
            Object.DestroyImmediate(enemy.GetComponent<CapsuleCollider>());

            CharacterController controller = enemy.AddComponent<CharacterController>();
            controller.height = 2f;
            controller.radius = 0.42f;
            controller.center = Vector3.zero;

            Health health = enemy.AddComponent<Health>();
            enemy.AddComponent<DamageFlash>();
            EnemyChaser ai = enemy.AddComponent<EnemyChaser>();
            enemy.AddComponent<EnemyProceduralAnimator>();
            ai.SetTarget(player);
            ai.SetCombatProfile(detectionRange, moveSpeed, patrolSpeed, attackInterval, rangedDamage, meleeDamage);
            Transform[] patrolPoints = new Transform[patrolPositions.Length];
            for (int i = 0; i < patrolPositions.Length; i++)
            {
                GameObject point = new GameObject(enemyName + " - Patrol " + (i + 1));
                point.transform.position = patrolPositions[i];
                patrolPoints[i] = point.transform;
            }
            ai.SetPatrolPoints(patrolPoints);
            enemy.GetComponent<Renderer>().sharedMaterial = CreateMaterial(uniformColor);
            return health;
        }

        private static void CreateCover(Vector3 position, Vector3 scale)
        {
            GameObject cover = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cover.name = "Concrete Cover";
            cover.transform.position = position;
            cover.transform.localScale = scale;
            cover.GetComponent<Renderer>().sharedMaterial = CreateMaterial(new Color(0.32f, 0.34f, 0.35f));
        }


        private static void CreateRuinedWall(Vector3 position, Vector3 scale, Color color)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Ruined Concrete Building";
            wall.transform.position = position;
            wall.transform.localScale = scale;
            wall.GetComponent<Renderer>().sharedMaterial = CreateMaterial(color);

            GameObject brokenTop = GameObject.CreatePrimitive(PrimitiveType.Cube);
            brokenTop.name = "Broken Wall Section";
            brokenTop.transform.position = position + new Vector3(0.35f, scale.y * 0.48f, 0.1f);
            brokenTop.transform.rotation = Quaternion.Euler(0f, 0f, 9f);
            brokenTop.transform.localScale = new Vector3(scale.x * 0.55f, 0.35f, scale.z * 0.9f);
            brokenTop.GetComponent<Renderer>().sharedMaterial = CreateMaterial(new Color(0.22f, 0.23f, 0.22f));
        }

        private static void CreateBarricade(Vector3 position, Vector3 scale)
        {
            GameObject barricade = GameObject.CreatePrimitive(PrimitiveType.Cube);
            barricade.name = "Military Road Barricade";
            barricade.transform.position = position;
            barricade.transform.localScale = scale;
            barricade.transform.rotation = Quaternion.Euler(0f, 12f, 0f);
            barricade.GetComponent<Renderer>().sharedMaterial = CreateMaterial(new Color(0.25f, 0.28f, 0.25f));
        }

        private static void CreateDebris(Vector3 center, int count)
        {
            Random.State previousState = Random.state;
            Random.InitState(Mathf.RoundToInt(center.x * 37f + center.z * 19f));
            Material debrisMaterial = CreateMaterial(new Color(0.31f, 0.29f, 0.25f));
            for (int i = 0; i < count; i++)
            {
                GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                piece.name = "Battlefield Rubble";
                piece.transform.position = center + new Vector3(Random.Range(-1.8f, 1.8f), Random.Range(0.08f, 0.22f), Random.Range(-1.8f, 1.8f));
                piece.transform.rotation = Quaternion.Euler(Random.Range(-12f, 12f), Random.Range(0f, 180f), Random.Range(-12f, 12f));
                piece.transform.localScale = new Vector3(Random.Range(0.2f, 0.65f), Random.Range(0.12f, 0.3f), Random.Range(0.2f, 0.55f));
                piece.GetComponent<Renderer>().sharedMaterial = debrisMaterial;
            }
            Random.state = previousState;
        }

        private static Material CreateMaterial(Color color)
        {
            EnsureFolder("Assets/Materials");
            string assetPath = "Assets/Materials/SP_" + ColorUtility.ToHtmlStringRGB(color) + ".mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (existing != null) return existing;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) throw new System.InvalidOperationException("No supported Unity material shader was found.");

            Material material = new Material(shader);
            material.color = color;
            AssetDatabase.CreateAsset(material, assetPath);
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
