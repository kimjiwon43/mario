using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mario.EditorTools
{
    /// <summary>
    /// 모델과 스테이지가 실제로 어떻게 보이는지 확인하는 도구.
    /// 프리팹의 렌더러·머티리얼을 로그로 남기고, 장면을 PNG로 찍는다.
    /// 배치 모드 -executeMethod Mario.EditorTools.Diagnostics.Run (-nographics 없이 실행).
    /// </summary>
    public static class Diagnostics
    {
        const string OutDir = "Logs/shots";
        const string ScenePath = "Assets/_Project/Scenes/Stage_1-1.unity";

        [MenuItem("Mario/Diagnostics/Report and Screenshots")]
        public static void Run()
        {
            Directory.CreateDirectory(OutDir);
            ReportPrefabs();
            CaptureStage();
            CapturePrefabs();
        }

        static void ReportPrefabs()
        {
            var sb = new StringBuilder("[Diag] 프리팹 보고\n");
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var renderers = prefab.GetComponentsInChildren<Renderer>(true);
                sb.AppendLine($"- {path}: renderers={renderers.Length}");
                foreach (var r in renderers)
                {
                    foreach (var m in r.sharedMaterials)
                    {
                        string shader = m != null && m.shader != null ? m.shader.name : "NULL";
                        bool tex = m != null && m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null;
                        bool mainTex = m != null && m.HasProperty("_MainTex") && m.GetTexture("_MainTex") != null;
                        sb.AppendLine($"    {r.name}: mat={(m != null ? m.name : "NULL")} shader={shader} baseMap={tex} mainTex={mainTex}");
                    }
                }
            }

            Debug.Log(sb.ToString());
        }

        static void CaptureStage()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var camObject = new GameObject("DiagCamera");
            var cam = camObject.AddComponent<Camera>();
            cam.fieldOfView = 50f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.45f, 0.7f, 1f);
            // 첫 렌더는 텍스처가 아직 올라오지 않아 잘못 보일 수 있어 한 번 버리고 시작한다.
            camObject.transform.position = new Vector3(6f, 4f, -15f);
            Shoot(cam, "warmup");
            Shoot(cam, "warmup2");
            foreach (var x in new[] { 0f, 22f, 46f, 84f, 126f })
            {
                camObject.transform.position = new Vector3(x + 6f, 4f, -15f);
                Shoot(cam, $"stage_x{x:0}");
            }

            Object.DestroyImmediate(camObject);
            EditorSceneManager.CloseScene(scene, false);
        }

        static void CapturePrefabs()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var lightObject = new GameObject("Light");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            lightObject.transform.rotation = Quaternion.Euler(40f, -30f, 0f);

            var camObject = new GameObject("DiagCamera");
            var cam = camObject.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.8f, 0.85f, 0.9f);

            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = Path.GetFileNameWithoutExtension(path);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                instance.transform.position = Vector3.zero;

                var renderers = instance.GetComponentsInChildren<Renderer>();
                if (renderers.Length > 0)
                {
                    Bounds b = renderers[0].bounds;
                    foreach (var r in renderers)
                    {
                        b.Encapsulate(r.bounds);
                    }

                    float size = Mathf.Max(b.size.x, b.size.y, b.size.z, 0.1f);
                    camObject.transform.position = b.center + new Vector3(0f, 0.1f * size, -size * 2.2f);
                    camObject.transform.LookAt(b.center);
                    Debug.Log($"[Diag] {name} bounds size={b.size} center={b.center}");
                    Shoot(cam, $"prefab_{name}");
                }

                Object.DestroyImmediate(instance);
            }

            Object.DestroyImmediate(camObject);
            EditorSceneManager.CloseScene(scene, false);
        }

        /// <summary>FBX 원본을 X축 0°, -90°, +90°로 돌려 정면에서 찍는다. 위쪽 축을 찾는 용도.</summary>
        [MenuItem("Mario/Diagnostics/Rotation Sheet")]
        public static void RotationSheet()
        {
            Directory.CreateDirectory(OutDir);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var lightObject = new GameObject("Light");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            lightObject.transform.rotation = Quaternion.Euler(30f, -30f, 0f);
            var camObject = new GameObject("DiagCamera");
            var cam = camObject.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.8f, 0.85f, 0.9f);

            var sb = new StringBuilder("[Diag] 원본 크기\n");
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Project/Art/Models" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = Path.GetFileNameWithoutExtension(path);
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (var rx in new[] { 0f, -90f, 90f })
                {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
                    instance.transform.rotation = Quaternion.Euler(rx, 0f, 0f);
                    var renderers = instance.GetComponentsInChildren<Renderer>();
                    Bounds b = renderers[0].bounds;
                    foreach (var r in renderers)
                    {
                        b.Encapsulate(r.bounds);
                    }

                    if (rx == 0f)
                    {
                        sb.AppendLine($"{name}: size={b.size}");
                    }

                    float size = Mathf.Max(b.size.x, b.size.y, b.size.z, 0.01f);
                    camObject.transform.position = b.center + new Vector3(0f, 0f, -size * 2.2f);
                    camObject.transform.LookAt(b.center);
                    Shoot(cam, $"rot_{name}_{(int)rx}");
                    Object.DestroyImmediate(instance);
                }
            }

            Debug.Log(sb.ToString());
            Object.DestroyImmediate(camObject);
            EditorSceneManager.CloseScene(scene, false);
        }

        /// <summary>텍스처를 입히고 세운 모델을 Y축 0/90/180/270°로 돌려 찍는다. 앞쪽(얼굴) 방향을 찾는 용도.</summary>
        [MenuItem("Mario/Diagnostics/Yaw Sheet")]
        public static void YawSheet()
        {
            Directory.CreateDirectory(OutDir);
            ModelTextureTools.ExtractAll();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var lightObject = new GameObject("Light");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            lightObject.transform.rotation = Quaternion.Euler(20f, 0f, 0f);
            var camObject = new GameObject("DiagCamera");
            var cam = camObject.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.8f, 0.85f, 0.9f);

            foreach (var name in new[] { "Enemy_Mushroom_01", "Enemy_Turtle_01", "Enemy_Bird_01", "Hazard_Spike_01", "Item_Coin_01", "Prop_Tree_01" })
            {
                var guids = AssetDatabase.FindAssets($"{name} t:Model", new[] { "Assets/_Project/Art/Models" });
                if (guids.Length == 0)
                {
                    continue;
                }

                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (var yaw in new[] { 0f, 90f, 180f, 270f })
                {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
                    instance.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(-90f, 0f, 0f);
                    ModelTextureTools.Apply(instance, path);
                    var renderers = instance.GetComponentsInChildren<Renderer>();
                    Bounds b = renderers[0].bounds;
                    foreach (var r in renderers)
                    {
                        b.Encapsulate(r.bounds);
                    }

                    float size = Mathf.Max(b.size.x, b.size.y, b.size.z, 0.01f);
                    camObject.transform.position = b.center + new Vector3(0f, 0f, -size * 2.2f);
                    camObject.transform.LookAt(b.center);
                    Shoot(cam, $"yaw_{name}_{(int)yaw}");
                    Object.DestroyImmediate(instance);
                }
            }

            Object.DestroyImmediate(camObject);
            EditorSceneManager.CloseScene(scene, false);
        }

        /// <summary>각 Anim FBX를 자기 자신의 클립으로 샘플링해서 의도된 자세를 찍는다. 그리고 다른 FBX 뼈대에 클립을 입힌 결과도 비교한다.</summary>
        [MenuItem("Mario/Diagnostics/Anim Own Clip Shots")]
        public static void AnimOwnClipShots()
        {
            Directory.CreateDirectory(OutDir);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var lightObject = new GameObject("Light");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            lightObject.transform.rotation = Quaternion.Euler(30f, -30f, 0f);
            var camObject = new GameObject("DiagCamera");
            var cam = camObject.AddComponent<Camera>();
            cam.fieldOfView = 30f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.75f, 0.85f, 0.95f);
            camObject.transform.position = new Vector3(0f, 1.0f, -7f);
            camObject.transform.LookAt(new Vector3(0f, 0.55f, 0f));

            var sb = new StringBuilder("[Hero] 자체 클립 샘플\n");
            string dir = "Assets/_Project/Art/Models/Hero";
            Shoot(cam, "warm_own");
            var yawReport = new StringBuilder("[Hero] 클립별 바라보는 방향(yaw)\n");
            foreach (var file in new[] { "Anim_Idle", "Anim_Walk", "Anim_Run", "Anim_Jump", "Anim_Cheer", "Anim_Run2", "Anim_RunJump", "Anim_Idle2", "Anim_Fall" })
            {
                string path = $"{dir}/{file}.fbx";
                if (!File.Exists(path))
                {
                    continue;
                }

                ModelImporterFix(path);
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
                instance.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                ModelTextureTools.Apply(instance, path);
                foreach (var t in new[] { 0.15f, 0.45f })
                {
                    float time = Mathf.Min(clip.length * t, clip.length);
                    clip.SampleAnimation(instance, time);
                    Shoot(cam, $"own_{file}_{(int)(t * 100)}");
                }

                var hips = instance.GetComponentsInChildren<Transform>().First(x => x.name == "Hips");
                sb.AppendLine($"{file}: clip={clip.name} len={clip.length:0.00} hipsLocalPos={hips.localPosition}");

                var leftLeg = instance.GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name == "LeftUpLeg");
                var rightLeg = instance.GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name == "RightUpLeg");
                if (leftLeg != null && rightLeg != null)
                {
                    var yaws = new StringBuilder();
                    instance.transform.rotation = Quaternion.identity;
                    for (int i = 0; i < 6; i++)
                    {
                        clip.SampleAnimation(instance, clip.length * i / 6f);
                        Vector3 lateral = rightLeg.position - leftLeg.position;
                        lateral.y = 0f;
                        Vector3 forward = Vector3.Cross(Vector3.up, lateral);
                        yaws.Append($" {Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg:0}");
                    }

                    yawReport.AppendLine($"{file}:{yaws}");
                }

                Object.DestroyImmediate(instance);
            }

            Debug.Log(yawReport.ToString());

            // 교차: Anim_Idle의 몸에 Anim_Run, Anim_Jump 클립 입히기
            {
                string bodyPath = $"{dir}/Anim_Idle.fbx";
                var body = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(bodyPath));
                body.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                ModelTextureTools.Apply(body, bodyPath);
                foreach (var file in new[] { "Anim_Run", "Anim_Jump" })
                {
                    string path = $"{dir}/{file}.fbx";
                    var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));
                    clip.SampleAnimation(body, clip.length * 0.3f);
                    Shoot(cam, $"cross_idleBody_{file}");
                }

                Object.DestroyImmediate(body);
            }

            Debug.Log(sb.ToString());
            Object.DestroyImmediate(camObject);
            EditorSceneManager.CloseScene(scene, false);
        }

        /// <summary>Player 프리팹을 세워 놓고 Idle/Walk/Run/Jump/Cheer 상태의 자세를 하나씩 찍는다.</summary>
        [MenuItem("Mario/Diagnostics/Hero Animation Shots")]
        public static void HeroAnimationShots()
        {
            Directory.CreateDirectory(OutDir);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var lightObject = new GameObject("Light");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            lightObject.transform.rotation = Quaternion.Euler(30f, -30f, 0f);
            var camObject = new GameObject("DiagCamera");
            var cam = camObject.AddComponent<Camera>();
            cam.fieldOfView = 30f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.75f, 0.85f, 0.95f);
            camObject.transform.position = new Vector3(0f, 1.0f, -7f);
            camObject.transform.LookAt(new Vector3(0f, 0.9f, 0f));

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab");
            var player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            player.transform.position = Vector3.zero;
            var animator = player.GetComponentInChildren<Animator>();
            var sb = new StringBuilder("[Hero] 애니메이션 샷\n");
            if (animator == null)
            {
                sb.AppendLine("Animator가 없습니다.");
            }
            else
            {
                animator.Rebind();
                Shoot(cam, "warm_hero");
                foreach (var (state, time) in new[] { ("Idle", 1.0f), ("Walk", 0.4f), ("Run", 0.2f), ("Jump", 0.6f), ("Cheer", 1.0f) })
                {
                    animator.SetBool("Grounded", state != "Jump");
                    animator.SetFloat("Speed", state == "Run" ? 9f : state == "Walk" ? 3f : 0f);
                    animator.Play(state, 0, 0f);
                    animator.Update(0f);
                    animator.Update(time);
                    var clips = animator.GetCurrentAnimatorClipInfo(0);
                    sb.AppendLine($"{state}: clip={(clips.Length > 0 ? clips[0].clip.name : "none")}");
                    Shoot(cam, $"heroanim_{state}");
                }

                // 클립을 모델에 직접 샘플링해서 뼈대와 맞는지 본다 (Animator 평가와 별개).
                animator.enabled = false;
                var model = animator.gameObject;
                sb.AppendLine($"animator avatar={(animator.avatar != null ? animator.avatar.name + " valid=" + animator.avatar.isValid + " human=" + animator.avatar.isHuman : "null")}");
                var hips = model.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Hips");
                sb.AppendLine($"hips bind localEuler={(hips != null ? hips.localEulerAngles.ToString() : "none")}");
                foreach (var clip in animator.runtimeAnimatorController.animationClips)
                {
                    float t = Mathf.Min(0.5f, clip.length * 0.25f);
                    clip.SampleAnimation(model, t);
                    var bindings = AnimationUtility.GetCurveBindings(clip);
                    sb.AppendLine($"sample {clip.name} t={t:0.00} len={clip.length:0.00} bindings={bindings.Length} firstPath='{(bindings.Length > 0 ? bindings[0].path : "")}' hipsEuler={(hips != null ? hips.localEulerAngles.ToString() : "none")}");
                    Shoot(cam, $"heroclip_{clip.name}");
                }

                // 각 클립이 바라보는 방향(모델 로컬 기준 yaw)을 여러 시점에서 재서 비교한다.
                var names = string.Join(", ", model.GetComponentsInChildren<Transform>().Select(t => t.name));
                sb.AppendLine($"bones: {names}");
                var left = model.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.ToLower().Contains("left") && (t.name.ToLower().Contains("upleg") || t.name.ToLower().Contains("thigh")));
                var right = model.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.ToLower().Contains("right") && (t.name.ToLower().Contains("upleg") || t.name.ToLower().Contains("thigh")));
                sb.AppendLine($"leg bones: {(left != null ? left.name : "none")} / {(right != null ? right.name : "none")}");
                if (left != null && right != null)
                {
                    foreach (var clip in animator.runtimeAnimatorController.animationClips)
                    {
                        var yaws = new StringBuilder();
                        for (int i = 0; i < 6; i++)
                        {
                            clip.SampleAnimation(model, clip.length * i / 6f);
                            Vector3 lateral = right.position - left.position;
                            lateral.y = 0f;
                            Vector3 forward = Vector3.Cross(Vector3.up, lateral);
                            float yaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
                            yaws.Append($" {yaw:0}");
                        }

                        sb.AppendLine($"facing yaw {clip.name}:{yaws}");
                    }
                }

                animator.enabled = true;

                // 전이 점검: 파라미터만 바꿔서 상태가 따라 바뀌는지 확인한다.
                animator.Rebind();
                animator.SetBool("Grounded", true);
                animator.SetFloat("Speed", 0f);
                Step(animator, 0.6f);
                sb.AppendLine($"transition start: Idle? {animator.GetCurrentAnimatorStateInfo(0).IsName("Idle")}");
                animator.SetFloat("Speed", 4f);
                Step(animator, 0.6f);
                sb.AppendLine($"Speed 4 -> Walk? {animator.GetCurrentAnimatorStateInfo(0).IsName("Walk")}");
                animator.SetFloat("Speed", 9f);
                Step(animator, 0.6f);
                sb.AppendLine($"Speed 9 -> Run? {animator.GetCurrentAnimatorStateInfo(0).IsName("Run")}");
                animator.SetBool("Grounded", false);
                Step(animator, 0.6f);
                sb.AppendLine($"Grounded false -> Jump? {animator.GetCurrentAnimatorStateInfo(0).IsName("Jump")}");
                animator.SetBool("Grounded", true);
                animator.SetFloat("Speed", 0f);
                Step(animator, 1.0f);
                sb.AppendLine($"landed, Speed 0 -> Idle? {animator.GetCurrentAnimatorStateInfo(0).IsName("Idle")}");
                animator.SetTrigger("Cheer");
                Step(animator, 0.6f);
                sb.AppendLine($"Cheer trigger -> Cheer? {animator.GetCurrentAnimatorStateInfo(0).IsName("Cheer")}");
            }

            Debug.Log(sb.ToString());
            Object.DestroyImmediate(camObject);
            EditorSceneManager.CloseScene(scene, false);
        }

        /// <summary>리깅된 주인공 FBX와 애니메이션 FBX의 뼈대, 클립, 방향을 보고한다.</summary>
        [MenuItem("Mario/Diagnostics/Inspect Hero")]
        public static void InspectHero()
        {
            Directory.CreateDirectory(OutDir);
            ModelTextureTools.ExtractAll();
            var sb = new StringBuilder("[Hero] 점검\n");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var lightObject = new GameObject("Light");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            lightObject.transform.rotation = Quaternion.Euler(20f, 0f, 0f);
            var camObject = new GameObject("DiagCamera");
            var cam = camObject.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.8f, 0.85f, 0.9f);

            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Project/Art/Models/Hero" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = Path.GetFileNameWithoutExtension(path);
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                sb.AppendLine($"== {name}: animationType={importer.animationType} importAnimation={importer.importAnimation}");
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var skinned = source.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                sb.AppendLine($"   skinnedMeshes={skinned.Length} transforms={source.GetComponentsInChildren<Transform>(true).Length}");
                foreach (var smr in skinned)
                {
                    sb.AppendLine($"   smr={smr.name} bones={smr.bones.Length} rootBone={(smr.rootBone != null ? smr.rootBone.name : "null")}");
                }

                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    {
                        sb.AppendLine($"   clip={clip.name} length={clip.length:0.00}s fps={clip.frameRate} loop={clip.isLooping} bindings={AnimationUtility.GetCurveBindings(clip).Length}");
                    }
                }

                if (name == "Hero_Mario_Rig" || name == "Anim_Idle")
                {
                    var tops = new StringBuilder("   hierarchy:");
                    foreach (Transform child in source.transform)
                    {
                        tops.Append($" {child.name}({child.childCount})");
                    }

                    sb.AppendLine(tops.ToString());
                    foreach (var yaw in new[] { 0f, 180f })
                    {
                        foreach (var rx in new[] { 0f, -90f })
                        {
                            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
                            instance.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(rx, 0f, 0f);
                            ModelTextureTools.Apply(instance, path);
                            var renderers = instance.GetComponentsInChildren<Renderer>();
                            Bounds b = renderers[0].bounds;
                            foreach (var r in renderers)
                            {
                                b.Encapsulate(r.bounds);
                            }

                            sb.AppendLine($"   view rx={rx} yaw={yaw}: bounds size={b.size}");
                            float size = Mathf.Max(b.size.x, b.size.y, b.size.z, 0.01f);
                            camObject.transform.position = b.center + new Vector3(0f, 0f, -size * 2.0f);
                            camObject.transform.LookAt(b.center);
                            Shoot(cam, $"hero_{name}_rx{(int)rx}_y{(int)yaw}");
                            Object.DestroyImmediate(instance);
                        }
                    }
                }
            }

            Debug.Log(sb.ToString());
            Object.DestroyImmediate(camObject);
            EditorSceneManager.CloseScene(scene, false);
        }

        static void ModelImporterFix(string path)
        {
            if (AssetImporter.GetAtPath(path) is ModelImporter importer && importer.animationType != ModelImporterAnimationType.Generic)
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.SaveAndReimport();
            }
        }

        static void Step(Animator animator, float seconds)
        {
            for (float t = 0f; t < seconds; t += 0.05f)
            {
                animator.Update(0.05f);
            }
        }

        static void Shoot(Camera cam, string name)
        {
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            File.WriteAllBytes($"{OutDir}/{name}.png", tex.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }
    }
}
