using System.IO;
using System.Linq;
using Mario.Data;
using Mario.Gameplay.Enemies;
using Mario.Gameplay.Items;
using Mario.Gameplay.Player;
using Mario.Gameplay.Stage;
using Mario.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Mario.EditorTools
{
    /// <summary>
    /// 스테이지 1-1 씬과 프리팹을 만든다. 메뉴 Mario/Setup/Build Stage 1-1 또는 배치 모드 -executeMethod로 실행.
    /// 캐릭터, 적, 블록, 코인, 땅, 배경, 깃대, 성까지 모두 VARCO 3D 모델을 쓴다.
    /// 주인공은 VARCO 3D로 리깅·애니메이션한 Hero_Mario_Rig + Anim_* 클립이다.
    /// </summary>
    public static class Stage11Builder
    {
        const string ModelDir = "Assets/_Project/Art/Models";
        const string PrefabDir = "Assets/_Project/Prefabs";
        const string MaterialDir = "Assets/_Project/Art/Materials";
        const string SettingsPath = "Assets/_Project/Settings/PlayerMovementSettings.asset";
        const string ScenePath = "Assets/_Project/Scenes/Stage_1-1.unity";
        const string PlayerPrefabPath = PrefabDir + "/Player.prefab";

        /// <summary>캐릭터(적, 주인공) 앞쪽을 +X(오른쪽)로 돌리는 Y축 각도. 모델은 기본적으로 +Z를 본다.</summary>
        const float ModelYaw = 90f;

        /// <summary>블록·코인·소품의 앞면이 카메라(-Z)를 보게 하는 Y축 각도.</summary>
        const float PropYaw = 180f;

        [MenuItem("Mario/Setup/Build Stage 1-1")]
        public static void Build()
        {
            ModelTextureTools.ExtractAll();
            GraphicsSetup.Apply();
            VfxBuilder.EnsureAll();

            var dirtMat = Mat("Stage_Dirt", new Color(0.38f, 0.25f, 0.14f));

            var walkerMushroom = MakeWalker("Enemy_Mushroom", ModelDir + "/Enemies/Enemy_Mushroom_01.fbx", 0.9f, 5f);
            var walkerTurtle = MakeWalker("Enemy_Turtle", ModelDir + "/Enemies/Enemy_Turtle_01.fbx", 0.8f, 6f);
            var flyerBird = MakeFlyer("Enemy_Bird", ModelDir + "/Enemies/Enemy_Bird_01.fbx", 0.8f);
            var coinPrefab = MakeCoin();
            var brickPrefab = MakeBlock("Block_Brick", ModelDir + "/Blocks/Block_Brick_01.fbx");
            var questionPrefab = MakeBlock("Block_Question", ModelDir + "/Blocks/Block_Question_01.fbx");
            var pipePrefab = MakeBlock("Block_Pipe", ModelDir + "/Blocks/Block_Pipe_01.fbx");
            var spikePrefab = MakeSpike();
            var treePrefab = MakeProp("Prop_Tree", ModelDir + "/Props/Prop_Tree_01.fbx", 3.5f);
            var bushPrefab = MakeProp("Prop_Bush", ModelDir + "/Props/Prop_Bush_01.fbx", 1.0f);

            var groundTile = MakeTile("Env_GroundTile", ModelDir + "/Environment/Env_Ground_01.fbx");
            var platformPrefab = MakePlatform("Env_Platform", ModelDir + "/Environment/Env_Platform_01.fbx");
            var hillPrefab = MakeProp("Env_Hill", ModelDir + "/Environment/Env_Hill_01.fbx", 1f);
            var mountainPrefab = MakeProp("Env_Mountain", ModelDir + "/Environment/Env_Mountain_01.fbx", 1f);
            var cloudPrefab = MakeProp("Env_Cloud", ModelDir + "/Environment/Env_Cloud_01.fbx", 1f);
            var castlePrefab = MakeProp("Env_Castle", ModelDir + "/Environment/Env_Castle_01.fbx", 1f);
            var goalPrefab = MakeGoalPrefab();

            // 먼 배경은 채도를 낮추고 차갑게, 가까운 놀이 영역은 따뜻하고 선명하게 해서 주인공이 배경에서 떠 보이게 한다.
            TintModelMaterial("Env_Hill_01", new Color(0.66f, 0.84f, 0.8f));
            TintModelMaterial("Env_Mountain_01", new Color(0.7f, 0.84f, 1f));
            // 주황 벽돌을 점토 질감 세계와 어울리게 살짝 가라앉힌다.
            TintModelMaterial("Block_Brick_01", new Color(0.96f, 0.86f, 0.76f));
            groundVariants = TintedVariants($"{MaterialDir}/Models/Env_Ground_01.mat", new Color(1f, 0.95f, 0.84f), new Color(0.9f, 1f, 0.94f));
            treeVariants = TintedVariants($"{MaterialDir}/Models/Prop_Tree_01.mat", new Color(1f, 0.82f, 0.5f), new Color(0.66f, 1f, 0.86f));

            ApplyHeroModel();
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (playerPrefab == null)
            {
                throw new FileNotFoundException("Player 프리팹이 없습니다. 먼저 Mario/Setup/001 Player Movement를 실행하세요.", PlayerPrefabPath);
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = BuildLighting();
            BuildAtmosphere(sun);

            var level = new GameObject("Level").transform;
            var decor = new GameObject("Decor").transform;
            var entities = new GameObject("Entities").transform;

            groundDeco = bushPrefab;

            // 지면과 구멍 (30~33, 70~74, 104~106). 겉면은 VARCO 땅 타일, 충돌은 구간마다 상자 하나.
            Ground(level, groundTile, dirtMat, -5f, 30f);
            Ground(level, groundTile, dirtMat, 33f, 70f);
            Ground(level, groundTile, dirtMat, 74f, 104f);
            Ground(level, groundTile, dirtMat, 106f, 140f);

            // 계단: 평지에 높낮이를 줘서 단조로운 일자 바닥을 깬다. 위로 올라가는 3단 계단이 두 곳 있다.
            Stairs(level, groundTile, 76, 3);
            Stairs(level, groundTile, 108, 3);

            // 파이프 (모델을 늘려 높이를 맞춘다)
            Pipe(pipePrefab, entities, 22f, 1.3f);
            Pipe(pipePrefab, entities, 48f, 1.9f);
            Pipe(pipePrefab, entities, 84f, 2.5f);
            Pipe(pipePrefab, entities, 120f, 1.9f);

            // 벽돌 블록: 낮은 줄(바닥 3), 높은 줄(바닥 5)
            for (int x = 40; x <= 43; x++)
            {
                PlaceAt(brickPrefab, entities, new Vector3(x + 0.5f, 3f, 0f), $"Brick_{x}");
            }

            for (int x = 58; x <= 60; x++)
            {
                PlaceAt(brickPrefab, entities, new Vector3(x + 0.5f, 4.2f, 0f), $"BrickHigh_{x}");
            }

            // 물음표 블록
            PlaceAt(questionPrefab, entities, new Vector3(45.5f, 3f, 0f), "Question_1");
            PlaceAt(questionPrefab, entities, new Vector3(64.5f, 3f, 0f), "Question_2");
            PlaceAt(questionPrefab, entities, new Vector3(66.5f, 3f, 0f), "Question_3");

            // 공중 발판 (VARCO 플랫폼)
            PlaceAt(platformPrefab, entities, new Vector3(90f, 4f, 0f), "Platform_90");
            PlaceAt(platformPrefab, entities, new Vector3(15.5f, 2.2f, 0f), "Platform_15");
            PlaceAt(platformPrefab, entities, new Vector3(101f, 3f, 0f), "Platform_101");

            // 코인 줄
            CoinRow(coinPrefab, entities, 6, 10, 1.5f);
            CoinRow(coinPrefab, entities, 40, 43, 4.55f);
            CoinRow(coinPrefab, entities, 58, 60, 5.45f);
            CoinRow(coinPrefab, entities, 64, 67, 4.55f);
            CoinRow(coinPrefab, entities, 88, 91, 5.25f);
            CoinRow(coinPrefab, entities, 100, 103, 4.5f);
            CoinRow(coinPrefab, entities, 124, 127, 1.5f);
            CoinRow(coinPrefab, entities, 14, 17, 3.5f);

            // 적: 버섯, 거북이, 나는 새
            foreach (var x in new[] { 12f, 36f, 66f, 96f, 126f })
            {
                Spawn(walkerMushroom, entities, new Vector3(x, 0f, 0f));
            }

            foreach (var x in new[] { 52f, 80f, 110f })
            {
                Spawn(walkerTurtle, entities, new Vector3(x, 0f, 0f));
            }

            foreach (var (x, y) in new[] { (20f, 2.5f), (58f, 3.5f), (100f, 5.5f) })
            {
                Spawn(flyerBird, entities, new Vector3(x, y, 0f));
            }

            // 가시 공
            foreach (var x in new[] { 46f, 92f, 116f })
            {
                Spawn(spikePrefab, entities, new Vector3(x, 0.38f, 0f));
            }

            // 깃대와 성
            Spawn(goalPrefab, entities, new Vector3(132f, 0f, 0f), "Goal");
            Spawn(castlePrefab, decor, new Vector3(137.5f, 0f, 2f), "Castle", 7f);

            // 나무와 덤불
            foreach (var x in new[] { 3f, 30f, 70f, 102f, 128f })
            {
                Spawn(treePrefab, decor, new Vector3(x, 0f, 1.5f)).AddComponent<WindSway>();
            }

            // 뒤쪽 나무 숲: 크기와 거리를 달리해서 언덕 앞에 겹겹이 깊이를 만든다.
            foreach (var (x, z, s) in new[] { (8f, 6f, 2.1f), (14f, 4.5f, 1.5f), (26f, 5.5f, 2f), (40f, 4f, 1.4f), (54f, 6f, 2.1f), (66f, 4.5f, 1.5f), (82f, 5f, 1.8f), (94f, 4f, 1.4f), (110f, 6f, 2f), (122f, 4.5f, 1.6f), (134f, 5.5f, 1.9f) })
            {
                var tree = Spawn(treePrefab, decor, new Vector3(x, 0f, z), "BackTree", s);
                tree.AddComponent<WindSway>();
                // 나무마다 색조를 달리해서(연두, 가을빛, 청록) 같은 나무가 반복되는 느낌을 줄인다.
                var variant = treeVariants[(int)(Hash(x * 1.7f) * treeVariants.Length) % treeVariants.Length];
                foreach (var treeRenderer in tree.GetComponentsInChildren<MeshRenderer>())
                {
                    treeRenderer.sharedMaterial = variant;
                }
            }

            foreach (var x in new[] { 10f, 44f, 76f, 96f, 136f })
            {
                Spawn(bushPrefab, decor, new Vector3(x, 0f, 1.2f));
            }

            // 중간 거리 채우기: 뒤쪽 언덕 사이에 작은 언덕과 나무를 더 둬서 가운데가 텅 비어 보이지 않게 한다.
            foreach (var (x, z, s) in new[] { (16f, 14f, 4.2f), (44f, 15f, 4.8f), (68f, 13f, 4f), (92f, 15f, 4.6f), (116f, 14f, 4.2f), (136f, 15f, 4.8f) })
            {
                var mid = Spawn(hillPrefab, decor, new Vector3(x, -0.2f, z), "MidHill", s);
                mid.transform.rotation = Quaternion.Euler(0f, Hash(x * 3f) * 180f, 0f);
            }

            foreach (var (x, z, s) in new[] { (20f, 11f, 1.9f), (36f, 12f, 1.6f), (58f, 11.5f, 2f), (80f, 12f, 1.7f), (104f, 11f, 1.9f), (124f, 12f, 1.6f) })
            {
                var far = Spawn(treePrefab, decor, new Vector3(x, 0f, z), "FarTree", s);
                far.AddComponent<WindSway>();
                var variant = treeVariants[(int)(Hash(x * 2.9f) * treeVariants.Length) % treeVariants.Length];
                foreach (var farRenderer in far.GetComponentsInChildren<MeshRenderer>())
                {
                    farRenderer.sharedMaterial = variant;
                }
            }

            // 앞쪽(카메라 쪽) 덤불: 화면 아래 모서리에 걸쳐 깊이감을 준다. 플레이 영역(Z=0)과 겹치지 않는다.
            // 주인공을 가리지 않도록 작게 만들고 아래로 내려서, 화면 아래 모서리에서 윗부분만 살짝 보이게 한다.
            foreach (var (x, s) in new[] { (6f, 1.1f), (19f, 0.9f), (38f, 1.15f), (56f, 0.95f), (79f, 1.1f), (91f, 0.9f), (113f, 1.15f), (126f, 0.95f), (136f, 1.1f) })
            {
                Spawn(bushPrefab, decor, new Vector3(x, -0.55f, -3.2f), "ForegroundBush", s).AddComponent<WindSway>();
            }

            // 먼 들판: 언덕 뒤로 이어지는 초원. 안개로 멀수록 하늘색에 녹아든다. (스카이박스 아래쪽이 회색으로 비는 것을 막는다)
            var meadow = GameObject.CreatePrimitive(PrimitiveType.Plane);
            meadow.name = "Meadow";
            Object.DestroyImmediate(meadow.GetComponent<Collider>());
            meadow.transform.SetParent(decor, false);
            meadow.transform.position = new Vector3(70f, -0.12f, 230f);
            meadow.transform.localScale = new Vector3(60f, 1f, 46f);
            var meadowRenderer = meadow.GetComponent<MeshRenderer>();
            meadowRenderer.sharedMaterial = MeadowMaterial();
            meadowRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // 연못: 넓은 풀밭에 파란 면을 두어 단조로움을 깬다. 하늘과 안개 색을 반사해 멀수록 하늘에 녹아든다.
            // 가장자리가 부드러운 타원 모양이라 각진 사각형으로 보이지 않는다.
            var water = PondMaterial();
            foreach (var (px, pz, sx, sz) in new[] { (28f, 16f, 34f, 13f), (96f, 19f, 40f, 16f), (62f, 30f, 32f, 15f) })
            {
                var pond = GameObject.CreatePrimitive(PrimitiveType.Quad);
                pond.name = "Pond";
                Object.DestroyImmediate(pond.GetComponent<Collider>());
                pond.transform.SetParent(decor, false);
                pond.transform.position = new Vector3(px, -0.07f, pz);
                pond.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                pond.transform.localScale = new Vector3(sx, sz, 1f);
                var pondRenderer = pond.GetComponent<MeshRenderer>();
                pondRenderer.sharedMaterial = water;
                pondRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                pondRenderer.receiveShadows = false;
            }

            // 먼 배경: 언덕, 산, 구름 (카메라가 가까워진 만큼 크기를 줄였고, 멀수록 안개로 흐려진다)
            foreach (var (x, s) in new[] { (4f, 6f), (28f, 7.5f), (50f, 6.5f), (75f, 6f), (98f, 7.5f), (122f, 6.5f), (142f, 7f) })
            {
                var hill = Spawn(hillPrefab, decor, new Vector3(x, -0.2f, 9f), "Hill", s);
                // 좌우를 뒤집고 살짝 돌려서 같은 언덕이 똑같이 반복되어 보이지 않게 한다.
                if (Hash(x * 2.3f) > 0.45f)
                {
                    hill.transform.localScale = new Vector3(-s, s, s);
                }

                hill.transform.rotation = Quaternion.Euler(0f, (Hash(x) - 0.5f) * 30f, 0f);
            }

            foreach (var (x, s) in new[] { (-8f, 11f), (24f, 13f), (60f, 11.5f), (96f, 13f), (132f, 12f) })
            {
                var mountain = Spawn(mountainPrefab, decor, new Vector3(x, -0.5f, 24f), "Mountain", s * (0.85f + Hash(x) * 0.4f));
                if (Hash(x * 1.9f) > 0.5f)
                {
                    var sc = mountain.transform.localScale;
                    mountain.transform.localScale = new Vector3(-sc.x, sc.y, sc.z);
                }
            }

            foreach (var (x, y, s) in new[] { (8f, 6.2f, 2f), (26f, 7f, 2.4f), (46f, 5.8f, 2f), (66f, 7.2f, 2.4f), (86f, 6f, 2f), (106f, 7f, 2.4f), (126f, 5.9f, 2f), (142f, 7f, 2.2f) })
            {
                var cloud = Spawn(cloudPrefab, decor, new Vector3(x, y, 13f), "Cloud", s);
                cloud.AddComponent<Sway>();
            }

            // 플레이어와 스폰 위치
            var spawn = new GameObject("PlayerSpawn").transform;
            spawn.position = new Vector3(0f, 0.02f, 0f);
            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.transform.position = spawn.position;

            // 림 라이트: 주인공 뒤쪽 위에서 차가운 빛, 앞쪽 위에서 따뜻한 빛을 비춰 윤곽을 밝게 살린다. 주인공을 따라다닌다.
            AddRimLight(player.transform, "RimBack", new Vector3(-0.9f, 2.6f, 2.4f), new Color(0.75f, 0.88f, 1f), 7f);
            AddRimLight(player.transform, "RimFront", new Vector3(1.2f, 2.2f, -2.6f), new Color(1f, 0.86f, 0.62f), 4.5f);

            // 카메라
            // 주인공이 화면 높이의 약 19%가 되도록 가깝게 잡고, 살짝 내려다본다.
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.transform.position = new Vector3(0f, 3.5f, -10.2f);
            cameraObject.transform.rotation = Quaternion.Euler(4f, 0f, 0f);
            var cam = cameraObject.AddComponent<Camera>();
            cam.fieldOfView = 38f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 480f;
            cam.allowHDR = true;
            cameraObject.AddComponent<AudioListener>();
            var cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cameraData.antialiasingQuality = AntialiasingQuality.High;
            var follow = cameraObject.AddComponent<CameraFollow>();
            SetFloat(follow, "baseHeight", 3.5f);

            // 따뜻한 햇빛 번짐: 카메라에 붙은 큰 부드러운 원. 산·언덕 뒤에 가려져 하늘에서만 보인다.
            var glow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            glow.name = "SunGlow";
            Object.DestroyImmediate(glow.GetComponent<Collider>());
            glow.transform.SetParent(cameraObject.transform, false);
            glow.transform.localPosition = new Vector3(7f, 5.2f, 70f);
            glow.transform.localScale = new Vector3(46f, 46f, 1f);
            var glowRenderer = glow.GetComponent<MeshRenderer>();
            glowRenderer.sharedMaterial = VfxBuilder.SunMaterial;
            glowRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            glowRenderer.receiveShadows = false;

            // 햇살 줄기: 해 쪽에서 비스듬히 뻗는 길고 옅은 빛. 산과 나무 뒤에 가려져서 하늘에서만 은은하게 보인다.
            var shafts = new[] { (8f, 6f, -32f, 90f, 7f), (2f, 7.5f, -24f, 110f, 9f), (-5f, 7f, -40f, 80f, 6f), (13f, 4.5f, -28f, 100f, 8f) };
            foreach (var (sx, sy, rot, length, width) in shafts)
            {
                var shaft = GameObject.CreatePrimitive(PrimitiveType.Quad);
                shaft.name = "LightShaft";
                Object.DestroyImmediate(shaft.GetComponent<Collider>());
                shaft.transform.SetParent(cameraObject.transform, false);
                shaft.transform.localPosition = new Vector3(sx, sy, 68f);
                shaft.transform.localRotation = Quaternion.Euler(0f, 0f, rot);
                shaft.transform.localScale = new Vector3(length, width, 1f);
                var shaftRenderer = shaft.GetComponent<MeshRenderer>();
                shaftRenderer.sharedMaterial = VfxBuilder.ShaftMaterial;
                shaftRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                shaftRenderer.receiveShadows = false;
            }

            // 떠다니는 꽃가루 반짝임: 카메라 앞에 붙여 두고 화면 전체에 은은한 생기를 준다.
            var ambient = (GameObject)PrefabUtility.InstantiatePrefab(VfxBuilder.Ambient, cameraObject.transform);
            ambient.transform.localPosition = new Vector3(0f, -0.5f, 9f);
            ambient.transform.localRotation = Quaternion.identity;
            var motor = player.GetComponent<PlayerMotor>();
            var settings = AssetDatabase.LoadAssetAtPath<PlayerMovementSettings>(SettingsPath);
            SetField(follow, "target", motor);
            SetField(follow, "settings", settings);
            SetFloat(follow, "stageMinX", -5f);
            SetFloat(follow, "stageMaxX", 141f);

            // 스테이지 관리자와 HUD
            var manager = new GameObject("StageManager");
            var controller = manager.AddComponent<StageController>();
            controller.Configure(motor, spawn, "1-1");
            manager.AddComponent<StageHud>();
            manager.AddComponent<ScreenshotTour>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            AssetDatabase.SaveAssets();
            Debug.Log("[Stage11] Stage_1-1 씬을 만들었습니다.");
        }

        // ---------- 주인공 ----------

        /// <summary>Player 프리팹의 캡슐을 리깅된 VARCO 모델로 바꾸고 Animator를 연결한다.</summary>
        static void ApplyHeroModel()
        {
            if (!File.Exists(HeroSetup.RigFbx))
            {
                Debug.LogWarning("[Stage11] 리깅된 주인공 모델이 없어 캡슐 자리표시자를 유지합니다.");
                return;
            }

            var controller = HeroSetup.EnsureController();
            var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                var visual = root.transform.Find("Visual");
                for (int i = visual.childCount - 1; i >= 0; i--)
                {
                    var child = visual.GetChild(i);
                    if (child.name == "Body" || child.name == "Face" || child.name == "HeroModel")
                    {
                        Object.DestroyImmediate(child.gameObject);
                    }
                }

                // 리깅된 FBX는 이미 Y가 위쪽이라 세우는 회전이 필요 없다. 앞쪽(+Z)만 +X로 돌린다.
                // 충돌 캡슐(1.6 m)보다 조금 크게 보여서 화면에서 주인공이 더 또렷하게 읽히게 한다.
                FitModel(visual, HeroSetup.RigFbx, new Vector3(0f, 1.95f, 0f), uniform: true, childName: "HeroModel", yaw: ModelYaw, uprightX: 0f);
                var model = visual.Find("HeroModel");
                AddOutline(model, 2.6f);
                var animator = model.GetComponent<Animator>();
                if (animator == null)
                {
                    animator = model.gameObject.AddComponent<Animator>();
                }

                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                var playerAnimator = root.GetComponent<PlayerAnimator>();
                if (playerAnimator == null)
                {
                    playerAnimator = root.AddComponent<PlayerAnimator>();
                }

                SetField(playerAnimator, "animator", animator);
                // run 클립은 몸이 90° 돌아 있어 달릴 때 -90°로 보정한다. 값을 직접 지정해서 프리팹에 저장된 옛 값에 기대지 않는다.
                SetFloat(playerAnimator, "runYawOffset", -90f);
                // 점프 때 눈에 띄게 늘어나고 착지 때 눌리도록 과장한다.
                SetFloat(playerAnimator, "stretchOnJump", 0.3f);
                SetFloat(playerAnimator, "squashOnLand", 0.4f);

                var playerFx = root.GetComponent<PlayerFx>();
                if (playerFx == null)
                {
                    playerFx = root.AddComponent<PlayerFx>();
                }

                SetField(playerFx, "dustFx", VfxBuilder.Dust);
                SetField(playerFx, "landFx", VfxBuilder.Land);

                var oldShadow = root.transform.Find("BlobShadow");
                if (oldShadow != null)
                {
                    Object.DestroyImmediate(oldShadow.gameObject);
                }

                AddBlobShadow(root.transform, 1.4f, 0.7f);
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ---------- 프리팹 ----------

        static GameObject MakeWalker(string name, string fbx, float height, float patrol)
        {
            var root = new GameObject(name) { layer = LayerMask.NameToLayer("Enemy") };
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
            var box = root.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, height * 0.5f, 0f);
            box.size = new Vector3(0.8f, height, 0.8f);
            var walker = root.AddComponent<WalkerEnemy>();
            SetFloat(walker, "moveSpeed", 2f);
            SetFloat(walker, "patrolRange", patrol);
            SetFloat(walker, "height", height);
            SetField(walker, "deathFx", VfxBuilder.StompPoof);
            FitModel(root.transform, fbx, new Vector3(0f, height, 0f), uniform: true, yaw: ModelYaw);
            AddOutline(root.transform.Find("Visual"), 3.4f);
            AddBlobShadow(root.transform, 1.05f, 0.6f);
            return SavePrefab(root, $"{PrefabDir}/{name}.prefab");
        }

        static GameObject MakeFlyer(string name, string fbx, float height)
        {
            var root = new GameObject(name) { layer = LayerMask.NameToLayer("Enemy") };
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
            var box = root.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, height * 0.5f, 0f);
            box.size = new Vector3(0.8f, height, 0.8f);
            var flyer = root.AddComponent<FlyingEnemy>();
            SetFloat(flyer, "height", height);
            SetField(flyer, "deathFx", VfxBuilder.StompPoof);
            FitModel(root.transform, fbx, new Vector3(0f, height, 0f), uniform: true, yaw: ModelYaw);
            AddOutline(root.transform.Find("Visual"), 3.4f);
            AddBlobShadow(root.transform, 0.8f, 0.4f);
            return SavePrefab(root, $"{PrefabDir}/{name}.prefab");
        }

        static GameObject MakeCoin()
        {
            var root = new GameObject("Coin") { layer = LayerMask.NameToLayer("Item") };
            var sphere = root.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 0.6f;
            sphere.center = new Vector3(0f, 0.45f, 0f);
            var coin = root.AddComponent<Coin>();
            SetField(coin, "pickupFx", VfxBuilder.CoinSparkle);
            FitModel(root.transform, ModelDir + "/Items/Item_Coin_01.fbx", new Vector3(0f, 0.9f, 0f), uniform: true, yaw: PropYaw);
            return SavePrefab(root, PrefabDir + "/Coin.prefab");
        }

        /// <summary>1 m 상자로 맞춘 블록. 씬에서 root.localScale로 크기를 늘려 쓴다.</summary>
        static GameObject MakeBlock(string name, string fbx)
        {
            var root = new GameObject(name) { layer = LayerMask.NameToLayer("Ground") };
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.5f, 0f);
            box.size = Vector3.one;
            FitModel(root.transform, fbx, Vector3.one, uniform: false, yaw: PropYaw);
            return SavePrefab(root, $"{PrefabDir}/{name}.prefab");
        }

        /// <summary>충돌 없이 보이기만 하는 땅 타일 (1 x 1 x 1).</summary>
        static GameObject MakeTile(string name, string fbx)
        {
            var root = new GameObject(name);
            FitModel(root.transform, fbx, Vector3.one, uniform: false, yaw: PropYaw);
            return SavePrefab(root, $"{PrefabDir}/{name}.prefab");
        }

        /// <summary>밟고 올라설 수 있는 공중 발판 (4 x 0.6 x 2).</summary>
        static GameObject MakePlatform(string name, string fbx)
        {
            var root = new GameObject(name) { layer = LayerMask.NameToLayer("Ground") };
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.3f, 0f);
            box.size = new Vector3(4f, 0.6f, 2f);
            FitModel(root.transform, fbx, new Vector3(4f, 0.6f, 2f), uniform: false, yaw: PropYaw);
            return SavePrefab(root, $"{PrefabDir}/{name}.prefab");
        }

        static GameObject MakeSpike()
        {
            var root = new GameObject("Hazard_Spike") { layer = LayerMask.NameToLayer("Hazard") };
            var sphere = root.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 0.5f;
            sphere.center = new Vector3(0f, 0.5f, 0f);
            root.AddComponent<SpikeHazard>();
            FitModel(root.transform, ModelDir + "/Props/Hazard_Spike_01.fbx", new Vector3(0f, 1f, 0f), uniform: true, yaw: PropYaw);
            AddBlobShadow(root.transform, 1.1f, 0.5f);
            return SavePrefab(root, PrefabDir + "/Hazard_Spike.prefab");
        }

        static GameObject MakeProp(string name, string fbx, float height)
        {
            var root = new GameObject(name);
            FitModel(root.transform, fbx, new Vector3(0f, height, 0f), uniform: true, yaw: PropYaw);
            return SavePrefab(root, $"{PrefabDir}/{name}.prefab");
        }

        /// <summary>깃대: VARCO 깃대 모델 + 닿으면 클리어하는 트리거.</summary>
        static GameObject MakeGoalPrefab()
        {
            var root = new GameObject("GoalFlag");
            var box = root.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 5f, 0f);
            box.size = new Vector3(1.5f, 10f, 1.5f);
            var goal = root.AddComponent<GoalFlag>();
            SetField(goal, "clearFx", VfxBuilder.Confetti);
            // 깃발이 옆에서 보이도록 90° 더 돌린다.
            FitModel(root.transform, ModelDir + "/Environment/Env_Flagpole_01.fbx", new Vector3(0f, 10f, 0f), uniform: true, yaw: PropYaw + 90f);
            return SavePrefab(root, PrefabDir + "/GoalFlag.prefab");
        }

        // ---------- 씬 요소 ----------

        static Light BuildLighting()
        {
            var sun = new GameObject("Sun");
            var light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.58f;
            light.color = new Color(1f, 0.95f, 0.85f);
            light.intensity = 1.25f;
            sun.transform.rotation = Quaternion.Euler(42f, -28f, 0f);

            // 역광(림 라이트): 카메라 쪽에서 비추는 약한 따뜻한 빛과 뒤쪽에서 오는 차가운 빛으로 캐릭터 윤곽을 밝게 살린다.
            // URP는 추가 라이트를 포인트·스폿으로 지원하므로 주인공 근처에 따라다니는 스폿 두 개를 둔다 (씬 빌더가 플레이어에 붙인다).
            return light;
        }

        /// <summary>하늘(프로시저럴 스카이박스), 3색 환경광, 안개(멀수록 흐려지는 깊이감), 후처리 볼륨.</summary>
        static void BuildAtmosphere(Light sun)
        {
            string skyPath = $"{MaterialDir}/Stage_Sky.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (sky == null)
            {
                sky = new Material(Shader.Find("Skybox/Procedural"));
                AssetDatabase.CreateAsset(sky, skyPath);
            }

            sky.SetFloat("_SunDisk", 0f);
            sky.SetFloat("_SunSize", 0.04f);
            sky.SetFloat("_AtmosphereThickness", 0.85f);
            sky.SetColor("_SkyTint", new Color(0.42f, 0.62f, 0.95f));
            sky.SetColor("_GroundColor", new Color(0.66f, 0.84f, 0.9f));
            sky.SetFloat("_Exposure", 1.35f);
            EditorUtility.SetDirty(sky);

            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.78f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.8f, 0.88f, 0.92f);
            RenderSettings.ambientGroundColor = new Color(0.5f, 0.45f, 0.36f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.68f, 0.84f, 0.95f);
            RenderSettings.fogStartDistance = 12f;
            RenderSettings.fogEndDistance = 105f;

            var profile = GraphicsSetup.BuildProfile();
            var volumeObject = new GameObject("PostProcess");
            var volume = volumeObject.AddComponent<UnityEngine.Rendering.Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        static void AddRimLight(Transform parent, string name, Vector3 localPosition, Color color, float intensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = 6.5f;
            light.shadows = LightShadows.None;
        }

        /// <summary>연못 머티리얼: 가장자리가 부드럽게 사라지는 타원 텍스처에 물빛을 입힌다 (밝은 중심에서 가장자리로 갈수록 옅어진다).</summary>
        static Material PondMaterial()
        {
            const string texturePath = "Assets/_Project/Art/Textures/Fx/Pond.png";
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float ny = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float edge = Mathf.Clamp01((1f - r) / 0.22f);
                    float shade = 0.78f + 0.22f * Mathf.Clamp01(1f - r);
                    tex.SetPixel(x, y, new Color(shade, shade, 1f, edge * edge * (3f - 2f * edge)));
                }
            }

            File.WriteAllBytes(texturePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texturePath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();

            const string materialPath = "Assets/_Project/Art/Materials/Stage_Pond.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(material, materialPath);
            }

            material.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            material.SetColor("_Color", new Color(0.34f, 0.66f, 0.9f, 0.96f));
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>캐릭터 외곽선: 렌더러에 외곽선 머티리얼을 한 장 더 붙인다 (마지막 서브메시를 한 번 더 그린다).</summary>
        static void AddOutline(Transform model, float width)
        {
            if (model == null)
            {
                return;
            }

            string path = $"{MaterialDir}/Outline_Character.mat";
            var outline = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (outline == null)
            {
                var shader = Shader.Find("Mario/CharacterOutline");
                if (shader == null)
                {
                    Debug.LogWarning("[Stage11] 외곽선 셰이더를 찾지 못했습니다.");
                    return;
                }

                outline = new Material(shader);
                AssetDatabase.CreateAsset(outline, path);
            }

            outline.SetColor("_Color", new Color(0.13f, 0.07f, 0.05f, 1f));
            outline.SetFloat("_Width", width);
            EditorUtility.SetDirty(outline);

            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                if (materials.Length > 0 && materials[materials.Length - 1] == outline)
                {
                    continue;
                }

                var withOutline = new Material[materials.Length + 1];
                materials.CopyTo(withOutline, 0);
                withOutline[materials.Length] = outline;
                renderer.sharedMaterials = withOutline;
            }
        }

        /// <summary>원본 머티리얼의 밝기·색조만 바꾼 변형 머티리얼을 만든다 (같은 텍스처, 다른 색).</summary>
        static Material[] TintedVariants(string baseMaterialPath, params Color[] tints)
        {
            var source = AssetDatabase.LoadAssetAtPath<Material>(baseMaterialPath);
            var result = new Material[tints.Length + 1];
            result[0] = source;
            for (int i = 0; i < tints.Length; i++)
            {
                string variantPath = baseMaterialPath.Replace(".mat", $"_v{i + 1}.mat");
                if (AssetDatabase.LoadAssetAtPath<Material>(variantPath) != null)
                {
                    AssetDatabase.DeleteAsset(variantPath);
                }

                var variant = new Material(source);
                variant.SetColor("_BaseColor", tints[i]);
                AssetDatabase.CreateAsset(variant, variantPath);
                result[i + 1] = variant;
            }

            return result;
        }

        static Material[] groundVariants;
        static Material[] treeVariants;

        /// <summary>풀밭 머티리얼: 퍼린 노이즈로 만든 연초록 얼룩 텍스처를 넓게 타일링해서 단색 느낌을 없앤다.</summary>
        static Material MeadowMaterial()
        {
            const string texturePath = "Assets/_Project/Art/Textures/Fx/Meadow.png";
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGB24, false);
            var deep = new Color(0.42f, 0.68f, 0.24f);
            var light = new Color(0.66f, 0.86f, 0.36f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;
                    float n = Mathf.PerlinNoise(u * 6f + 3f, v * 6f + 7f) * 0.6f + Mathf.PerlinNoise(u * 18f, v * 18f) * 0.3f + Mathf.PerlinNoise(u * 48f, v * 48f) * 0.1f;
                    float stripe = (Mathf.Sin(v * Mathf.PI * 2f * 8f) * 0.5f + 0.5f) * 0.12f;
                    tex.SetPixel(x, y, Color.Lerp(deep, light, Mathf.Clamp01(n + stripe)));
                }
            }

            File.WriteAllBytes(texturePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texturePath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.SaveAndReimport();

            var material = Mat("Stage_Meadow", Color.white);
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            material.SetTextureScale("_BaseMap", new Vector2(60f, 46f));
            material.SetFloat("_Smoothness", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>캐릭터 발밑에 붙는 부드러운 그림자. 바닥을 따라가고 높이 뜨면 작아진다.</summary>
        static void AddBlobShadow(Transform parent, float size, float alpha)
        {
            var go = new GameObject("BlobShadow");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(size, size, 1f);

            var sprite = go.AddComponent<SpriteRenderer>();
            sprite.sprite = VfxBuilder.BlobSprite;
            sprite.sharedMaterial = VfxBuilder.SpriteMaterial;
            sprite.color = new Color(0f, 0f, 0f, alpha);
            sprite.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sprite.receiveShadows = false;

            var blob = go.AddComponent<BlobShadow>();
            SetField(blob, "owner", parent);
            SetFloat(blob, "baseSize", size);
            SetFloat(blob, "baseAlpha", alpha);
        }

        /// <summary>
        /// 지면 구간. 충돌은 상자 하나, 겉면은 VARCO 땅 타일을 1 m 간격으로 깐다(앞뒤 2줄).
        /// 타일 아래는 흙색 상자로 채운다.
        /// </summary>
        static void Ground(Transform parent, GameObject tile, Material dirt, float fromX, float toX)
        {
            float width = toX - fromX;
            var segment = new GameObject($"Ground_{fromX}_{toX}") { layer = LayerMask.NameToLayer("Ground"), isStatic = true };
            segment.transform.SetParent(parent, false);
            segment.transform.position = new Vector3(fromX + width * 0.5f, 0f, 0f);
            var collider = segment.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, -1.5f, 0f);
            collider.size = new Vector3(width, 3f, 2f);

            // 맨 위 줄은 앞뒤 2줄(윗면이 보인다). 그 아래는 앞줄만 3줄 더 쌓아 흙벽 무늬가 이어지게 한다.
            int count = Mathf.CeilToInt(width);
            for (int i = 0; i < count; i++)
            {
                float x = fromX + i + 0.5f;
                foreach (var z in new[] { -0.5f, 0.5f })
                {
                    var t = (GameObject)PrefabUtility.InstantiatePrefab(tile, segment.transform);
                    t.transform.position = new Vector3(x, -1f, z);
                    t.isStatic = true;
                    VaryTile(t, x, z);
                }

                for (int row = 2; row <= 4; row++)
                {
                    var t = (GameObject)PrefabUtility.InstantiatePrefab(tile, segment.transform);
                    t.transform.position = new Vector3(x, -row, -0.5f);
                    t.isStatic = true;
                    VaryTile(t, x, -row);
                }
            }

            // 잔디 위 작은 덤불을 군데군데 흩뿌려서 단조로운 띠를 깨뜨린다. (시작 지점, 파이프, 가시, 깃대 주변은 비운다)
            if (groundDeco != null)
            {
                float dx = 2.5f;
                while (dx < width - 1.5f)
                {
                    float x = fromX + dx;
                    float h = Hash(x);
                    if (!NearReserved(x))
                    {
                        var tuft = (GameObject)PrefabUtility.InstantiatePrefab(groundDeco, segment.transform);
                        tuft.transform.position = new Vector3(x, 0.02f, 0.5f + h * 0.35f);
                        tuft.transform.localScale = Vector3.one * (0.3f + Hash(x + 5f) * 0.28f);
                        tuft.name = "GroundTuft";
                    }

                    dx += 3.4f + h * 2.6f;
                }
            }

            // 타일 아래는 어두운 흙색으로 채워서 화면 아래가 비어 보이지 않게 한다.
            var fill = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fill.name = "Dirt";
            Object.DestroyImmediate(fill.GetComponent<Collider>());
            fill.transform.SetParent(segment.transform, false);
            fill.transform.position = new Vector3(fromX + width * 0.5f, -7f, 0f);
            fill.transform.localScale = new Vector3(width, 6f, 2f);
            fill.GetComponent<MeshRenderer>().sharedMaterial = dirt;
        }

        static GameObject groundDeco;

        /// <summary>땅 타일마다 색조와 좌우 방향을 조금씩 달리해서 똑같은 무늬가 반복되는 느낌을 줄인다.</summary>
        static void VaryTile(GameObject tile, float x, float z)
        {
            float h = Hash(x * 3.1f + z * 7.7f);
            var renderer = tile.GetComponentInChildren<MeshRenderer>();
            if (renderer != null && groundVariants != null && groundVariants.Length > 0)
            {
                renderer.sharedMaterial = groundVariants[(int)(h * groundVariants.Length) % groundVariants.Length];
            }

            if (Hash(x * 5.3f + z) > 0.5f)
            {
                tile.transform.localScale = new Vector3(-1f, 1f, 1f);
            }
        }

        /// <summary>모델 머티리얼의 기본 색조를 바꾼다 (텍스처는 그대로).</summary>
        static void TintModelMaterial(string name, Color tint)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/Models/{name}.mat");
            if (material != null)
            {
                material.SetColor("_BaseColor", tint);
                EditorUtility.SetDirty(material);
            }
        }

        static float Hash(float x)
        {
            return Mathf.Abs(Mathf.Sin(x * 12.9898f) * 43758.5453f) % 1f;
        }

        static bool NearReserved(float x)
        {
            if (x < 3.5f || (x > 127f && x < 137f))
            {
                return true;
            }

            foreach (var p in new[] { 22f, 48f, 84f, 120f })
            {
                if (Mathf.Abs(x - p) < 1.8f)
                {
                    return true;
                }
            }

            foreach (var s in new[] { 46f, 92f, 116f })
            {
                if (Mathf.Abs(x - s) < 1.5f)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>올라가는 계단. 한 칸이 땅 타일 하나 폭이고 높이가 1, 2, 3으로 커진다. 충돌은 칸마다 상자 하나.</summary>
        static void Stairs(Transform parent, GameObject tile, int startX, int steps)
        {
            for (int i = 0; i < steps; i++)
            {
                float height = i + 1;
                float x = startX + i + 0.5f;
                var step = new GameObject($"Step_{startX + i}") { layer = LayerMask.NameToLayer("Ground"), isStatic = true };
                step.transform.SetParent(parent, false);
                step.transform.position = new Vector3(x, 0f, 0f);
                var collider = step.AddComponent<BoxCollider>();
                collider.center = new Vector3(0f, height * 0.5f, 0f);
                collider.size = new Vector3(1f, height, 2f);

                for (int k = 0; k < (int)height; k++)
                {
                    var front = (GameObject)PrefabUtility.InstantiatePrefab(tile, step.transform);
                    front.transform.position = new Vector3(x, k, -0.5f);
                    front.isStatic = true;
                    VaryTile(front, x, k + 20f);
                }

                var back = (GameObject)PrefabUtility.InstantiatePrefab(tile, step.transform);
                back.transform.position = new Vector3(x, height - 1f, 0.5f);
                back.isStatic = true;
                VaryTile(back, x, 40f);
            }
        }

        /// <summary>파이프: 블록 프리팹을 폭 1.6, 높이 h로 늘려 놓는다.</summary>
        static void Pipe(GameObject blockPrefab, Transform parent, float x, float height)
        {
            var pipe = (GameObject)PrefabUtility.InstantiatePrefab(blockPrefab, parent);
            pipe.transform.position = new Vector3(x, 0f, 0f);
            pipe.transform.localScale = new Vector3(1.6f, height, 1.6f);
            pipe.name = $"Pipe_{x}";
        }

        static void PlaceAt(GameObject prefab, Transform parent, Vector3 bottomCenter, string name)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.position = bottomCenter;
            go.name = name;
        }

        static GameObject Spawn(GameObject prefab, Transform parent, Vector3 position, string name = null, float scale = 1f)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * scale;
            if (name != null)
            {
                go.name = name;
            }

            return go;
        }

        static void CoinRow(GameObject coinPrefab, Transform parent, int fromX, int toX, float y)
        {
            for (int x = fromX; x <= toX; x++)
            {
                Spawn(coinPrefab, parent, new Vector3(x + 0.5f, y, 0f), $"Coin_{x}_{y:0.0}");
            }
        }

        // ---------- 모델 맞추기 ----------

        /// <summary>
        /// FBX를 자식으로 붙이고 크기를 맞춘 뒤, 바닥(y=0)과 중심(x,z=0)에 놓는다.
        /// uprightX: 정적 VARCO 모델은 Z가 위쪽이라 -90°로 세운다. 리깅된 모델은 이미 Y-up이라 0.
        /// uniform이면 targetSize.y 높이에 맞추고, 아니면 targetSize 상자에 맞춰 축별로 조정한다.
        /// </summary>
        static void FitModel(Transform parent, string fbxPath, Vector3 targetSize, bool uniform, string childName = "Visual", float yaw = 0f, float uprightX = -90f)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (source == null)
            {
                throw new FileNotFoundException("모델을 찾을 수 없습니다.", fbxPath);
            }

            var model = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
            model.name = childName;
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(uprightX, 0f, 0f);
            model.transform.localScale = Vector3.one;
            ModelTextureTools.Apply(model, fbxPath);

            Bounds b = Measure(model.transform);
            Vector3 scale;
            if (uniform)
            {
                scale = Vector3.one * (targetSize.y / Mathf.Max(b.size.y, 0.0001f));
            }
            else
            {
                scale = new Vector3(
                    targetSize.x / Mathf.Max(b.size.x, 0.0001f),
                    targetSize.y / Mathf.Max(b.size.y, 0.0001f),
                    targetSize.z / Mathf.Max(b.size.z, 0.0001f));
            }

            model.transform.localScale = scale;
            b = Measure(model.transform);
            model.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
        }

        static Bounds Measure(Transform t)
        {
            var renderers = t.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                throw new System.InvalidOperationException($"{t.name}에 렌더러가 없습니다.");
            }

            Bounds total = renderers[0].bounds;
            foreach (var r in renderers)
            {
                total.Encapsulate(r.bounds);
            }

            return total;
        }

        // ---------- 공용 ----------

        static GameObject SavePrefab(GameObject root, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static Material Mat(string name, Color color)
        {
            string path = $"{MaterialDir}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            return material;
        }

        static void SetField(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetFloat(Object target, string field, float value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
