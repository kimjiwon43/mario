using System.IO;
using System.Linq;
using Mario.Data;
using Mario.Gameplay.Player;
using Mario.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Mario.EditorTools
{
    /// <summary>
    /// 001 준비·연결 작업을 자동화한다: URP 설정(T001), 설정 에셋(T010), Player 프리팹(T036), 검증 씬(T092).
    /// 메뉴 Mario/Setup/001 Player Movement 또는 배치 모드 -executeMethod Mario.EditorTools.MarioProjectSetup.Run 으로 실행.
    /// 여러 번 실행해도 같은 결과가 나온다 (프리팹과 씬은 다시 만든다).
    /// </summary>
    public static class MarioProjectSetup
    {
        const string Root = "Assets/_Project";
        const string SettingsDir = Root + "/Settings";
        const string PrefabDir = Root + "/Prefabs";
        const string SceneDir = Root + "/Scenes";
        const string MaterialDir = Root + "/Art/Materials";

        const string InputActionsPath = Root + "/Input/MarioControls.inputactions";
        const string MovementSettingsPath = SettingsDir + "/PlayerMovementSettings.asset";
        const string RendererPath = SettingsDir + "/URP_Renderer.asset";
        const string PipelinePath = SettingsDir + "/URP_Pipeline.asset";
        const string PhysicsMaterialPath = SettingsDir + "/PlayerNoFriction.asset";
        const string PlayerPrefabPath = PrefabDir + "/Player.prefab";
        const string SandboxScenePath = SceneDir + "/Sandbox_001.unity";

        const float PlayerHeight = 1.6f;
        const float PlayerRadius = 0.4f;

        [MenuItem("Mario/Setup/001 Player Movement")]
        public static void Run()
        {
            EnsureFolders();
            EnsureUrp();

            var settings = EnsureAsset<PlayerMovementSettings>(MovementSettingsPath);
            var physicsMaterial = EnsurePhysicsMaterial();
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            if (actions == null)
            {
                throw new FileNotFoundException("Input Actions 에셋을 불러올 수 없습니다.", InputActionsPath);
            }

            var map = actions.FindActionMap("Player", throwIfNotFound: true);
            foreach (var actionName in new[] { "Move", "Jump", "Run", "Pause" })
            {
                map.FindAction(actionName, throwIfNotFound: true);
            }

            var playerMaterial = EnsureLitMaterial("Placeholder_Player", new Color(0.85f, 0.15f, 0.15f));
            var faceMaterial = EnsureLitMaterial("Placeholder_PlayerFace", new Color(0.98f, 0.85f, 0.7f));
            var groundMaterial = EnsureLitMaterial("Placeholder_Ground", new Color(0.55f, 0.35f, 0.2f));

            var prefab = BuildPlayerPrefab(settings, physicsMaterial, actions, playerMaterial, faceMaterial);
            BuildSandboxScene(prefab, settings, groundMaterial);

            AssetDatabase.SaveAssets();
            Debug.Log("[MarioSetup] 001 준비 완료");
        }

        static void EnsureFolders()
        {
            foreach (var dir in new[] { SettingsDir, PrefabDir, SceneDir, MaterialDir, Root + "/Art/Models", Root + "/Art/Textures", Root + "/Audio" })
            {
                EnsureFolder(dir);
            }
        }

        static void EnsureFolder(string dir)
        {
            if (AssetDatabase.IsValidFolder(dir))
            {
                return;
            }

            string parent = Path.GetDirectoryName(dir).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(dir));
        }

        static void EnsureUrp()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, RendererPath);
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }

            QualitySettings.SetQualityLevel(current, false);
        }

        static T EnsureAsset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }

            return asset;
        }

        static PhysicsMaterial EnsurePhysicsMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(PhysicsMaterialPath);
            if (material == null)
            {
                material = new PhysicsMaterial("PlayerNoFriction");
                AssetDatabase.CreateAsset(material, PhysicsMaterialPath);
            }

            material.dynamicFriction = 0f;
            material.staticFriction = 0f;
            material.bounciness = 0f;
            material.frictionCombine = PhysicsMaterialCombine.Minimum;
            material.bounceCombine = PhysicsMaterialCombine.Minimum;
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material EnsureLitMaterial(string name, Color color)
        {
            string path = $"{MaterialDir}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    throw new FileNotFoundException("URP Lit 셰이더를 찾을 수 없습니다.");
                }

                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            return material;
        }

        static GameObject BuildPlayerPrefab(PlayerMovementSettings settings, PhysicsMaterial physicsMaterial,
            InputActionAsset actions, Material bodyMaterial, Material faceMaterial)
        {
            var root = new GameObject("Player") { layer = LayerMask.NameToLayer("Player") };

            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, PlayerHeight * 0.5f, 0f);
            capsule.height = PlayerHeight;
            capsule.radius = PlayerRadius;
            capsule.sharedMaterial = physicsMaterial;

            var body = root.AddComponent<Rigidbody>();
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;

            var reader = root.AddComponent<PlayerInputReader>();
            SetField(reader, "actions", actions);

            var sensor = root.AddComponent<GroundSensor>();
            var sensorObject = new SerializedObject(sensor);
            sensorObject.FindProperty("groundMask").intValue = LayerMask.GetMask("Ground");
            sensorObject.ApplyModifiedPropertiesWithoutUndo();

            var motor = root.AddComponent<PlayerMotor>();
            SetField(motor, "settings", settings);
            root.AddComponent<ScreenLeftBound>();

            // Visual: 3D 모델 자리. 지금은 캡슐 + 바라보는 방향 표시용 얼굴 상자 (헌장 D-6).
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);

            var bodyMesh = CreateVisualPrimitive(PrimitiveType.Capsule, visual.transform, bodyMaterial);
            bodyMesh.name = "Body";
            bodyMesh.transform.localPosition = new Vector3(0f, PlayerHeight * 0.5f, 0f);
            bodyMesh.transform.localScale = new Vector3(PlayerRadius * 2f, PlayerHeight * 0.5f, PlayerRadius * 2f);

            var face = CreateVisualPrimitive(PrimitiveType.Cube, visual.transform, faceMaterial);
            face.name = "Face";
            face.transform.localPosition = new Vector3(PlayerRadius * 0.85f, PlayerHeight * 0.72f, 0f);
            face.transform.localScale = new Vector3(0.25f, 0.18f, 0.35f);

            var facing = root.AddComponent<PlayerFacing>();
            SetField(facing, "motor", motor);
            SetField(facing, "visual", visual.transform);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static GameObject CreateVisualPrimitive(PrimitiveType type, Transform parent, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        static void BuildSandboxScene(GameObject playerPrefab, PlayerMovementSettings settings, Material groundMaterial)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var lightObject = new GameObject("Directional Light");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var level = new GameObject("Level").transform;

            // 시작 평지 → 구멍 → 계단 → 천장 → 공중 발판 → 평지 → 벽 (001 수동 검증용)
            Ground(level, groundMaterial, -5f, 30f, 0f);
            Ground(level, groundMaterial, 33f, 60f, 0f);
            for (int i = 0; i < 4; i++)
            {
                Block(level, groundMaterial, new Vector3(40.5f + i, 0.5f + i * 0.5f, 0f), new Vector3(1f, 1f + i, 2f), $"Step_{i + 1}");
            }

            Block(level, groundMaterial, new Vector3(53f, PlayerHeight + 2f + 0.5f, 0f), new Vector3(6f, 1f, 2f), "Ceiling_2m");
            Block(level, groundMaterial, new Vector3(63.5f, 1.75f, 0f), new Vector3(3f, 0.5f, 2f), "Platform_A");
            Block(level, groundMaterial, new Vector3(69.5f, 2.75f, 0f), new Vector3(3f, 0.5f, 2f), "Platform_B");
            Ground(level, groundMaterial, 75f, 120f, 0f);
            Block(level, groundMaterial, new Vector3(120.5f, 5f, 0f), new Vector3(1f, 10f, 2f), "Wall");

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.transform.position = new Vector3(0f, 0.02f, 0f);

            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.transform.position = new Vector3(0f, 4f, -15f);
            var cam = cameraObject.AddComponent<Camera>();
            cam.fieldOfView = 50f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.45f, 0.7f, 1f);
            cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<UniversalAdditionalCameraData>();
            var follow = cameraObject.AddComponent<CameraFollow>();
            SetField(follow, "target", player.GetComponent<PlayerMotor>());
            SetField(follow, "settings", settings);
            var followObject = new SerializedObject(follow);
            followObject.FindProperty("stageMinX").floatValue = -5f;
            followObject.FindProperty("stageMaxX").floatValue = 121f;
            followObject.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, SandboxScenePath);

            var scenes = EditorBuildSettings.scenes.Where(s => s.path != SandboxScenePath).ToList();
            scenes.Add(new EditorBuildSettingsScene(SandboxScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static void Ground(Transform parent, Material material, float fromX, float toX, float topY)
        {
            float width = toX - fromX;
            Block(parent, material, new Vector3(fromX + width * 0.5f, topY - 0.5f, 0f), new Vector3(width, 1f, 2f), $"Ground_{fromX}_{toX}");
        }

        static void Block(Transform parent, Material material, Vector3 center, Vector3 size, string name)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.layer = LayerMask.NameToLayer("Ground");
            go.isStatic = true;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        static void SetField(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            if (property == null)
            {
                throw new System.MissingFieldException(target.GetType().Name, field);
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
