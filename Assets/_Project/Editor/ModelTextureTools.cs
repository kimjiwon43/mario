using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Mario.EditorTools
{
    /// <summary>
    /// VARCO 3D가 내보낸 FBX에는 base_color, normal 텍스처가 PNG로 들어 있는데 Unity가 연결하지 못해 모델이 하얗게 보인다.
    /// FBX 안의 PNG를 꺼내 Art/Textures에 저장하고, URP Lit 머티리얼을 만들어 연결한다.
    /// 규칙: FBX 안의 첫 PNG = base color, 둘째 PNG = normal map.
    /// </summary>
    public static class ModelTextureTools
    {
        const string ModelRoot = "Assets/_Project/Art/Models";
        const string TextureDir = "Assets/_Project/Art/Textures";
        const string MaterialDir = "Assets/_Project/Art/Materials/Models";

        static readonly byte[] PngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        static readonly byte[] PngEnd = { 0x49, 0x45, 0x4E, 0x44, 0xAE, 0x42, 0x60, 0x82 };

        [MenuItem("Mario/Tools/Extract Model Textures")]
        public static void ExtractAll()
        {
            Directory.CreateDirectory(TextureDir);
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { ModelRoot }))
            {
                Extract(AssetDatabase.GUIDToAssetPath(guid));
            }

            AssetDatabase.Refresh();
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TextureDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                bool isNormal = path.EndsWith("_normal.png", StringComparison.OrdinalIgnoreCase);
                var wanted = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                if (importer.textureType != wanted || importer.anisoLevel != 8 || !importer.mipmapEnabled)
                {
                    importer.textureType = wanted;
                    importer.anisoLevel = 8;
                    importer.mipmapEnabled = true;
                    importer.SaveAndReimport();
                }
            }
        }

        /// <summary>FBX 한 개에서 PNG를 꺼낸다. 이미 있으면 건너뛴다.</summary>
        public static void Extract(string fbxAssetPath)
        {
            string name = Path.GetFileNameWithoutExtension(fbxAssetPath);
            string basePath = $"{TextureDir}/{name}_base.png";
            string normalPath = $"{TextureDir}/{name}_normal.png";
            if (File.Exists(basePath))
            {
                return;
            }

            byte[] data = File.ReadAllBytes(fbxAssetPath);
            int count = 0;
            int pos = 0;
            while (count < 2)
            {
                int start = IndexOf(data, PngSignature, pos);
                if (start < 0)
                {
                    break;
                }

                int end = IndexOf(data, PngEnd, start);
                if (end < 0)
                {
                    break;
                }

                int length = end + PngEnd.Length - start;
                var png = new byte[length];
                Buffer.BlockCopy(data, start, png, 0, length);
                File.WriteAllBytes(count == 0 ? basePath : normalPath, png);
                count++;
                pos = end + PngEnd.Length;
            }

            if (count == 0)
            {
                Debug.LogWarning($"[ModelTextures] {name}: FBX에서 PNG를 찾지 못했습니다.");
            }
        }

        /// <summary>FBX 이름에 맞는 텍스처 머티리얼을 만들어 돌려준다. 텍스처가 없으면 null.</summary>
        public static Material EnsureMaterial(string fbxAssetPath)
        {
            string name = Path.GetFileNameWithoutExtension(fbxAssetPath);
            Extract(fbxAssetPath);
            AssetDatabase.Refresh();

            string basePath = $"{TextureDir}/{name}_base.png";
            string normalPath = $"{TextureDir}/{name}_normal.png";
            var baseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(basePath);
            if (baseTexture == null)
            {
                return null;
            }

            if (File.Exists(normalPath))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(normalPath);
                if (importer != null && importer.textureType != TextureImporterType.NormalMap)
                {
                    importer.textureType = TextureImporterType.NormalMap;
                    importer.SaveAndReimport();
                }
            }

            Directory.CreateDirectory(MaterialDir);
            string materialPath = $"{MaterialDir}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, materialPath);
            }

            material.SetTexture("_BaseMap", baseTexture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.25f);
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            if (normal != null)
            {
                material.SetTexture("_BumpMap", normal);
                material.EnableKeyword("_NORMALMAP");
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>모델 아래 모든 렌더러에 텍스처 머티리얼을 입힌다.</summary>
        public static void Apply(GameObject modelRoot, string fbxAssetPath)
        {
            var material = EnsureMaterial(fbxAssetPath);
            if (material == null)
            {
                return;
            }

            foreach (var renderer in modelRoot.GetComponentsInChildren<Renderer>(true))
            {
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    slots[i] = material;
                }

                renderer.sharedMaterials = slots;
            }
        }

        static int IndexOf(byte[] data, byte[] pattern, int from)
        {
            int last = data.Length - pattern.Length;
            for (int i = from; i <= last; i++)
            {
                if (data[i] != pattern[0])
                {
                    continue;
                }

                bool match = true;
                for (int j = 1; j < pattern.Length; j++)
                {
                    if (data[i + j] != pattern[j])
                    {
                        match = false;
                        break;
                    }
                }

                if (match)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
