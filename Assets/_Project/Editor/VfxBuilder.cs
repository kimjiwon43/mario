using System.IO;
using UnityEditor;
using UnityEngine;

namespace Mario.EditorTools
{
    /// <summary>
    /// 이펙트 프리팹(코인 반짝임, 밟기 먼지, 달리기 먼지, 착지 먼지, 클리어 꽃가루)과 블롭 그림자 스프라이트를 만든다.
    /// 텍스처는 코드로 그려서 PNG로 저장한다. 파티클은 Sprites/Default 셰이더를 쓴다.
    /// </summary>
    public static class VfxBuilder
    {
        const string TextureDir = "Assets/_Project/Art/Textures/Fx";
        const string MaterialDir = "Assets/_Project/Art/Materials";
        const string PrefabDir = "Assets/_Project/Prefabs/Fx";

        public static GameObject CoinSparkle { get; private set; }

        public static GameObject StompPoof { get; private set; }

        public static GameObject Dust { get; private set; }

        public static GameObject Land { get; private set; }

        public static GameObject Confetti { get; private set; }

        public static GameObject Ambient { get; private set; }

        public static Material SunMaterial { get; private set; }

        public static Material ShaftMaterial { get; private set; }

        public static Sprite BlobSprite { get; private set; }

        public static Material SpriteMaterial { get; private set; }

        [MenuItem("Mario/Setup/Build VFX")]
        public static void EnsureAll()
        {
            Directory.CreateDirectory(TextureDir);
            Directory.CreateDirectory(PrefabDir);

            var soft = WriteTexture("Fx_Soft", 64, SoftPixel);
            var star = WriteTexture("Fx_Star", 64, StarPixel);
            var blob = WriteTexture("Fx_Blob", 128, BlobPixel);
            var chip = WriteTexture("Fx_Chip", 64, ChipPixel);
            var shaft = WriteTexture("Fx_Shaft", 128, ShaftPixel);
            var ring = WriteTexture("Fx_Ring", 128, RingPixel);
            AssetDatabase.Refresh();

            ConfigureTexture(soft, sprite: false);
            ConfigureTexture(star, sprite: false);
            ConfigureTexture(blob, sprite: true);
            ConfigureTexture(chip, sprite: false);
            ConfigureTexture(shaft, sprite: false);
            ConfigureTexture(ring, sprite: false);

            var ringMat = EnsureMaterial("Fx_Ring", AssetDatabase.LoadAssetAtPath<Texture2D>(ring));
            var chipMat = EnsureMaterial("Fx_Chip", AssetDatabase.LoadAssetAtPath<Texture2D>(chip));
            ShaftMaterial = EnsureMaterial("Fx_Shaft", AssetDatabase.LoadAssetAtPath<Texture2D>(shaft));
            ShaftMaterial.SetColor("_Color", new Color(1f, 0.94f, 0.7f, 0.2f));
            EditorUtility.SetDirty(ShaftMaterial);

            var softMat = EnsureMaterial("Fx_Soft", AssetDatabase.LoadAssetAtPath<Texture2D>(soft));
            var starMat = EnsureMaterial("Fx_Star", AssetDatabase.LoadAssetAtPath<Texture2D>(star));
            BlobSprite = AssetDatabase.LoadAssetAtPath<Sprite>(blob);
            SpriteMaterial = starMat;

            SunMaterial = EnsureMaterial("Fx_Sun", AssetDatabase.LoadAssetAtPath<Texture2D>(soft));
            SunMaterial.SetColor("_Color", new Color(1f, 0.93f, 0.62f, 0.55f));
            EditorUtility.SetDirty(SunMaterial);

            // 코인 반짝임은 가산(빛이 더해지는) 셰이더로 그려서 초록 배경 위에서도 밝게 빛나게 한다. 셰이더가 없으면 일반 별 머티리얼을 쓴다.
            var additiveShader = Shader.Find("Legacy Shaders/Particles/Additive");
            var sparkleMat = starMat;
            if (additiveShader != null)
            {
                string addPath = $"{MaterialDir}/Fx_StarAdd.mat";
                sparkleMat = AssetDatabase.LoadAssetAtPath<Material>(addPath);
                if (sparkleMat == null)
                {
                    sparkleMat = new Material(additiveShader);
                    AssetDatabase.CreateAsset(sparkleMat, addPath);
                }

                sparkleMat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(star));
                sparkleMat.SetColor("_TintColor", new Color(1f, 0.85f, 0.4f, 0.55f));
                EditorUtility.SetDirty(sparkleMat);
            }

            CoinSparkle = MakeCoinSparkle(sparkleMat, ringMat);
            StompPoof = MakeStompPoof(softMat, ringMat);
            Dust = MakeDust(softMat);
            Land = MakeLand(softMat);
            Confetti = MakeConfetti(chipMat);
            Ambient = MakeAmbient(starMat);
            AssetDatabase.SaveAssets();
            Debug.Log("[Vfx] 이펙트 프리팹을 만들었습니다.");
        }

        // ---------- 텍스처 ----------

        delegate float PixelFunc(float x, float y);

        static string WriteTexture(string name, int size, PixelFunc alpha)
        {
            string path = $"{TextureDir}/{name}.png";
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float ny = (y + 0.5f) / size * 2f - 1f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(alpha(nx, ny))));
                }
            }

            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return path;
        }

        static float SoftPixel(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            return Mathf.Pow(Mathf.Clamp01(1f - r), 1.3f);
        }

        static float StarPixel(float x, float y)
        {
            float d = Mathf.Sqrt(Mathf.Abs(x)) + Mathf.Sqrt(Mathf.Abs(y));
            float star = Mathf.Clamp01((1f - d) * 3.2f);
            float r = Mathf.Sqrt(x * x + y * y);
            float glow = Mathf.Pow(Mathf.Clamp01(1f - r * 1.5f), 2f) * 0.8f;
            return Mathf.Max(star, glow);
        }

        /// <summary>가장자리가 또렷한 색종이 조각 (부드러운 원은 흐려 보인다).</summary>
        static float ChipPixel(float x, float y)
        {
            float r = Mathf.Max(Mathf.Abs(x) * 1.15f, Mathf.Abs(y));
            return Mathf.Clamp01((0.92f - r) * 14f);
        }

        /// <summary>가로로 길게 퍼지는 빛줄기: 세로 방향으로 부드럽게 사라지고 가로 방향으로 천천히 옅어진다.</summary>
        static float ShaftPixel(float x, float y)
        {
            float across = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(y)), 2.2f);
            float along = Mathf.Clamp01(1f - Mathf.Abs(x));
            return across * along;
        }

        /// <summary>속이 빈 둥근 고리 (충격파).</summary>
        static float RingPixel(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float inner = Mathf.Clamp01((r - 0.68f) / 0.1f);
            float outer = Mathf.Clamp01((0.96f - r) / 0.1f);
            return inner * outer;
        }

        static float BlobPixel(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            return Mathf.Pow(Mathf.Clamp01(1f - r), 1.5f);
        }

        static void ConfigureTexture(string path, bool sprite)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            if (sprite)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 128f;
            }

            importer.SaveAndReimport();
        }

        static Material EnsureMaterial(string name, Texture2D texture)
        {
            string path = $"{MaterialDir}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetTexture("_MainTex", texture);
            material.SetColor("_Color", Color.white);
            EditorUtility.SetDirty(material);
            return material;
        }

        // ---------- 파티클 프리팹 ----------

        static ParticleSystem NewSystem(string name, Material mat, float duration, bool loop)
        {
            var go = new GameObject(name);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            var main = ps.main;
            main.duration = duration;
            main.loop = loop;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;
            return ps;
        }

        static void FadeOut(ParticleSystem ps, float fadeStart = 0.35f)
        {
            var color = ps.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(1f, fadeStart), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;
        }

        static GameObject Save(ParticleSystem ps, string name)
        {
            string path = $"{PrefabDir}/{name}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(ps.gameObject, path);
            Object.DestroyImmediate(ps.gameObject);
            return prefab;
        }

        /// <summary>충격파 고리: 한 번 크게 퍼지며 사라지는 하얀 링. 부모 이펙트의 자식으로 붙인다.</summary>
        static void AddRing(ParticleSystem parent, Material ringMat, float maxSize, Color color, float lifetime)
        {
            var go = new GameObject("Ring");
            go.transform.SetParent(parent.transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = ringMat;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            var main = ps.main;
            main.duration = lifetime;
            main.loop = false;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.None;
            main.startLifetime = lifetime;
            main.startSpeed = 0f;
            main.startSize = maxSize;
            main.startColor = color;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });

            var shape = ps.shape;
            shape.enabled = false;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.15f), new Keyframe(0.35f, 0.75f), new Keyframe(1f, 1f)));

            FadeOut(ps, 0.12f);
        }

        static GameObject MakeCoinSparkle(Material mat, Material ringMat)
        {
            var ps = NewSystem("Fx_CoinSparkle", mat, 0.8f, false);
            AddRing(ps, ringMat, 1.6f, new Color(1f, 0.9f, 0.4f, 0.9f), 0.35f);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.95f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 0.5f;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.25f), new Color(1f, 1f, 0.8f));

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 16) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.12f;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0f)));

            var rotation = ps.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-3f, 3f);

            FadeOut(ps, 0.4f);
            return Save(ps, "Fx_CoinSparkle");
        }

        static GameObject MakeStompPoof(Material mat, Material ringMat)
        {
            var ps = NewSystem("Fx_StompPoof", mat, 0.6f, false);
            AddRing(ps, ringMat, 2.6f, new Color(1f, 1f, 1f, 0.95f), 0.32f);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.65f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.35f);
            main.gravityModifier = -0.05f;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.98f, 0.92f, 0.9f), new Color(0.95f, 0.88f, 0.75f, 0.85f));

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 12) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.18f;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 1.6f)));

            FadeOut(ps, 0.25f);
            return Save(ps, "Fx_StompPoof");
        }

        static GameObject MakeDust(Material mat)
        {
            var ps = NewSystem("Fx_Dust", mat, 0.5f, false);
            ps.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.7f);
            main.startColor = new Color(0.96f, 0.92f, 0.8f, 0.75f);

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 4) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 25f;
            shape.radius = 0.08f;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 1.7f)));

            FadeOut(ps, 0.2f);
            return Save(ps, "Fx_Dust");
        }

        static GameObject MakeLand(Material mat)
        {
            var ps = NewSystem("Fx_Land", mat, 0.6f, false);
            ps.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 3.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 0.85f);
            main.startColor = new Color(0.96f, 0.92f, 0.8f, 0.8f);

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.25f;
            shape.radiusThickness = 0f;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, 1.5f)));

            FadeOut(ps, 0.2f);
            return Save(ps, "Fx_Land");
        }

        /// <summary>화면 전체에 천천히 떠다니는 반짝이는 꽃가루. 계속 반복되고 사라지지 않는다.</summary>
        static GameObject MakeAmbient(Material mat)
        {
            var ps = NewSystem("Fx_Ambient", mat, 8f, true);
            var main = ps.main;
            main.stopAction = ParticleSystemStopAction.None;
            main.prewarm = true;
            main.maxParticles = 90;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.22f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.97f, 0.7f, 0.85f), new Color(1f, 1f, 1f, 0.7f));
            main.gravityModifier = -0.01f;

            var emission = ps.emission;
            emission.rateOverTime = 9f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(28f, 9f, 8f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.35f;
            noise.frequency = 0.35f;

            var rotation = ps.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.2f, 1f), new Keyframe(0.8f, 1f), new Keyframe(1f, 0f)));

            FadeOut(ps, 0.7f);
            return Save(ps, "Fx_Ambient");
        }

        static GameObject MakeConfetti(Material mat)
        {
            var ps = NewSystem("Fx_Confetti", mat, 1.2f, false);
            ps.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(5f, 11f);
            // 리본 모양: 가늘고 긴 조각 (정사각형 조각은 화면을 덮어 지저분해 보인다)
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(0.1f, 0.18f);
            main.startSizeY = new ParticleSystem.MinMaxCurve(0.36f, 0.7f);
            main.startSizeZ = new ParticleSystem.MinMaxCurve(1f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 1.1f;

            var palette = new Gradient();
            palette.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.3f, 0.3f), 0f),
                    new GradientColorKey(new Color(1f, 0.85f, 0.2f), 0.2f),
                    new GradientColorKey(new Color(0.3f, 0.85f, 0.4f), 0.4f),
                    new GradientColorKey(new Color(0.3f, 0.7f, 1f), 0.6f),
                    new GradientColorKey(new Color(0.8f, 0.4f, 1f), 0.8f),
                    new GradientColorKey(new Color(1f, 0.6f, 0.8f), 1f),
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            main.startColor = new ParticleSystem.MinMaxGradient(palette) { mode = ParticleSystemGradientMode.RandomColor };

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 90), new ParticleSystem.Burst(0.25f, 60) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 38f;
            shape.radius = 0.3f;

            var rotation = ps.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-6f, 6f);

            FadeOut(ps, 0.7f);
            return Save(ps, "Fx_Confetti");
        }
    }
}
