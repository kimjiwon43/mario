using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Mario.EditorTools
{
    /// <summary>
    /// 그래픽 품질 설정: URP 에셋(MSAA, 그림자), 렌더러 후처리, 후처리 볼륨 프로필(블룸, 톤매핑, 색 보정, 비네트).
    /// </summary>
    public static class GraphicsSetup
    {
        const string PipelinePath = "Assets/_Project/Settings/URP_Pipeline.asset";
        const string RendererPath = "Assets/_Project/Settings/URP_Renderer.asset";
        const string ProfilePath = "Assets/_Project/Settings/PostProcess_Stage.asset";

        [MenuItem("Mario/Setup/Graphics Quality")]
        public static void Apply()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline != null)
            {
                pipeline.msaaSampleCount = 4;
                pipeline.shadowDistance = 55f;
                pipeline.shadowCascadeCount = 2;
                pipeline.supportsHDR = true;

                // 그림자: 해상도를 올리고 부드럽게 해서 네모난 경계가 도드라지지 않게 한다.
                pipeline.maxAdditionalLightsCount = 4;
                var serialized = new SerializedObject(pipeline);
                SetIfFound(serialized, "m_AdditionalLightsRenderingMode", 1);
                SetIfFound(serialized, "m_MainLightShadowmapResolution", 4096);
                SetIfFound(serialized, "m_SoftShadowsSupported", true);
                SetIfFound(serialized, "m_SoftShadowQuality", 3);
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(pipeline);
            }

            // 모든 품질 단계: 이방성 필터링(땅 타일 윗면처럼 비스듬히 보이는 면을 선명하게)과 수직 동기화(화면 찢어짐 방지).
            int previous = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                QualitySettings.vSyncCount = 1;
            }

            QualitySettings.SetQualityLevel(previous, false);

            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (renderer != null && renderer.postProcessData == null)
            {
                var data = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                if (data != null)
                {
                    renderer.postProcessData = data;
                    EditorUtility.SetDirty(renderer);
                }
                else
                {
                    Debug.LogWarning("[Graphics] PostProcessData 에셋을 찾지 못했습니다. 후처리가 꺼질 수 있습니다.");
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[Graphics] URP 설정 적용 (postProcessData={(renderer != null && renderer.postProcessData != null)})");
        }

        static void SetIfFound(SerializedObject serialized, string name, object value)
        {
            var property = serialized.FindProperty(name);
            if (property == null)
            {
                Debug.LogWarning($"[Graphics] URP 설정 항목 '{name}'을 찾지 못했습니다.");
                return;
            }

            switch (value)
            {
                case int i:
                    property.intValue = i;
                    break;
                case bool b:
                    property.boolValue = b;
                    break;
            }
        }

        /// <summary>스테이지용 후처리 프로필을 새로 만든다.</summary>
        public static VolumeProfile BuildProfile()
        {
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath) != null)
            {
                AssetDatabase.DeleteAsset(ProfilePath);
            }

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.32f);
            bloom.scatter.Override(0.62f);

            var tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.Neutral);

            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.0f);
            color.contrast.Override(22f);
            color.saturation.Override(6f);

            var white = profile.Add<WhiteBalance>(true);
            white.temperature.Override(7f);

            // 멀리 있는 산과 언덕을 살짝 흐리게 해서 플레이 영역(약 12.5 m)이 또렷하게 떠 보이게 한다.
            var depth = profile.Add<DepthOfField>(true);
            depth.mode.Override(DepthOfFieldMode.Gaussian);
            depth.gaussianStart.Override(26f);
            depth.gaussianEnd.Override(95f);
            depth.gaussianMaxRadius.Override(0.9f);
            depth.highQualitySampling.Override(true);

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.24f);
            vignette.smoothness.Override(0.55f);

            foreach (var component in profile.components)
            {
                AssetDatabase.AddObjectToAsset(component, profile);
            }

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(ProfilePath);
            return profile;
        }
    }
}
