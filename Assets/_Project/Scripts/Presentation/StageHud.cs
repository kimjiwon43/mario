using Mario.Gameplay.Stage;
using UnityEngine;

namespace Mario.Presentation
{
    /// <summary>
    /// 상단 HUD(점수, 코인, 스테이지, 시간, 목숨)와 클리어·게임오버 문구. (006 FR-001, FR-014, FR-015)
    /// 1080p 기준 좌표로 그리고 화면 높이에 맞춰 크기를 조절한다. 모든 요소는 안전 여백 안에 둔다.
    /// </summary>
    public sealed class StageHud : MonoBehaviour
    {
        const float RefHeight = 1080f;
        const float Margin = 36f;

        static readonly Color PanelColor = new Color(0.1f, 0.14f, 0.3f, 0.78f);
        static readonly Color PanelRim = new Color(1f, 0.84f, 0.42f, 0.75f);
        static readonly Color Gold = new Color(1f, 0.83f, 0.2f);
        static readonly Color Cream = new Color(1f, 0.97f, 0.88f);
        static readonly Color Shadow = new Color(0.05f, 0.08f, 0.16f, 0.9f);

        [SerializeField] StageController stage;

        Font font;
        GUIStyle small;
        GUIStyle value;
        GUIStyle banner;
        GUIStyle hint;
        struct Popup
        {
            public Vector3 World;
            public string Text;
            public float Age;
            public float Offset;
        }

        readonly System.Collections.Generic.List<Popup> popups = new System.Collections.Generic.List<Popup>();
        float coinPulse;
        int lastCoins;
        float clearTime;
        float hurtFlash;
        float respawnFade;

        void Awake()
        {
            if (stage == null)
            {
                stage = FindFirstObjectByType<StageController>();
            }
        }

        void OnEnable()
        {
            StageEvents.PlayerHurt += OnHurt;
            StageEvents.PlayerRespawned += OnRespawned;
            StageEvents.ScorePopup += OnScorePopup;
        }

        void OnDisable()
        {
            StageEvents.PlayerHurt -= OnHurt;
            StageEvents.PlayerRespawned -= OnRespawned;
            StageEvents.ScorePopup -= OnScorePopup;
        }

        void OnScorePopup(Vector3 world, string text)
        {
            // 같은 순간에 여러 개가 생기면 위로 차곡차곡 쌓아서 글자가 겹치지 않게 한다.
            int recent = 0;
            foreach (var existing in popups)
            {
                if (existing.Age < 0.3f)
                {
                    recent++;
                }
            }

            popups.Add(new Popup { World = world + Vector3.up * 0.6f, Text = text, Age = 0f, Offset = recent * 52f });
        }

        void OnHurt()
        {
            hurtFlash = 1f;
        }

        void OnRespawned()
        {
            respawnFade = 1f;
        }

        void Update()
        {
            if (stage == null)
            {
                return;
            }

            hurtFlash = Mathf.MoveTowards(hurtFlash, 0f, Time.unscaledDeltaTime * 3.6f);
            respawnFade = Mathf.MoveTowards(respawnFade, 0f, Time.unscaledDeltaTime * 1.8f);
            for (int i = popups.Count - 1; i >= 0; i--)
            {
                var popup = popups[i];
                popup.Age += Time.unscaledDeltaTime;
                if (popup.Age > 1.1f)
                {
                    popups.RemoveAt(i);
                }
                else
                {
                    popups[i] = popup;
                }
            }

            if (stage.Coins != lastCoins)
            {
                lastCoins = stage.Coins;
                coinPulse = 1f;
            }

            coinPulse = Mathf.MoveTowards(coinPulse, 0f, Time.deltaTime * 3.5f);
            if (stage.IsCleared || stage.IsGameOver)
            {
                clearTime += Time.deltaTime;
            }
        }

        void OnGUI()
        {
            if (stage == null || Event.current.type != EventType.Repaint)
            {
                return;
            }

            EnsureStyles();
            float s = Screen.height / RefHeight;
            var oldMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float w = Screen.width / s;
            float h = RefHeight;

            DrawScreenEffects(w, h);
            DrawBottomShade(w, h);
            DrawPopups(s);
            DrawTopBar(w);
            DrawHint(w, h);
            DrawBanner(w, h);

            GUI.matrix = oldMatrix;
        }

        void DrawTopBar(float w)
        {
            float y = Margin - 8f;
            float ph = 84f;

            // 점수
            Panel(new Rect(Margin, y, 330f, ph));
            Label(new Rect(Margin + 22f, y + 8f, 280f, 28f), "SCORE", small, Cream * 0.85f);
            Label(new Rect(Margin + 22f, y + 32f, 290f, 56f), $"{stage.Score:000000}", value, Color.white);

            // 코인
            float coinX = Margin + 330f + 24f;
            Panel(new Rect(coinX, y, 220f, ph));
            float pulse = 1f + coinPulse * 0.18f;
            float iconSize = 56f * pulse;
            DrawCoinIcon(new Rect(coinX + 22f - (iconSize - 56f) * 0.5f, y + ph * 0.5f - iconSize * 0.5f, iconSize, iconSize));
            Label(new Rect(coinX + 94f, y + 18f, 120f, 56f), $"×{stage.Coins:00}", value, coinPulse > 0.05f ? Color.Lerp(Color.white, Gold, coinPulse) : Color.white);

            // 월드 (가운데)
            Panel(new Rect(w * 0.5f - 110f, y, 220f, ph));
            Label(new Rect(w * 0.5f - 110f, y + 8f, 220f, 28f), "WORLD", small, Cream * 0.85f, TextAnchor.UpperCenter);
            Label(new Rect(w * 0.5f - 110f, y + 32f, 220f, 56f), stage.StageName, value, Color.white, TextAnchor.UpperCenter);

            // 목숨
            float livesX = w - Margin - 200f - 24f - 220f;
            Panel(new Rect(livesX, y, 200f, ph));
            DrawCapIcon(new Rect(livesX + 20f, y + ph * 0.5f - 30f, 60f, 60f));
            Label(new Rect(livesX + 92f, y + 18f, 100f, 56f), $"×{stage.Lives}", value, Color.white);

            // 시간
            float timeX = w - Margin - 220f;
            bool low = stage.TimeLeft <= 100f;
            Panel(new Rect(timeX, y, 220f, ph));
            Label(new Rect(timeX, y + 8f, 220f, 28f), "TIME", small, Cream * 0.85f, TextAnchor.UpperCenter);
            float blink = low ? (Mathf.Sin(Time.time * 6f) * 0.5f + 0.5f) : 0f;
            Label(new Rect(timeX, y + 32f, 220f, 56f), $"{Mathf.CeilToInt(stage.TimeLeft):000}", value,
                low ? Color.Lerp(new Color(1f, 0.45f, 0.4f), Color.white, blink) : Color.white, TextAnchor.UpperCenter);
        }

        /// <summary>코인·적을 처리한 자리에서 위로 떠오르며 사라지는 점수 표시.</summary>
        void DrawPopups(float scale)
        {
            var cam = Camera.main;
            if (cam == null)
            {
                return;
            }

            foreach (var popup in popups)
            {
                Vector3 screen = cam.WorldToScreenPoint(popup.World);
                if (screen.z <= 0f)
                {
                    continue;
                }

                float t = popup.Age / 1.1f;
                float rise = Mathf.Sin(t * Mathf.PI * 0.5f) * 110f;
                float alpha = Mathf.Clamp01((1f - t) * 3f);
                float pop = 1f + Mathf.Max(0f, 0.25f - popup.Age) * 2.4f;
                float x = screen.x / scale;
                float y = (Screen.height - screen.y) / scale - rise - popup.Offset;
                var old = GUI.matrix;
                GUIUtility.ScaleAroundPivot(new Vector2(pop, pop), new Vector2(x, y));
                Label(new Rect(x - 90f, y - 24f, 180f, 48f), popup.Text, value, Gold, TextAnchor.MiddleCenter, alpha);
                GUI.matrix = old;
            }
        }

        /// <summary>화면 전체 연출: 시작할 때 어둠에서 밝아지기, 피격 때 붉은 번쩍임, 리스폰 때 짧은 암전. HUD 아래에 그려서 HUD는 그대로 보인다.</summary>
        void DrawScreenEffects(float w, float h)
        {
            float intro = Mathf.Clamp01(1f - Time.timeSinceLevelLoad / 0.9f);
            float dark = Mathf.Max(intro, respawnFade * 0.85f);
            if (dark > 0.01f)
            {
                DrawRect(new Rect(0f, 0f, w, h), new Color(0.02f, 0.04f, 0.1f, dark));
            }

            if (hurtFlash > 0.01f)
            {
                // 처음 한순간은 하얗게 번쩍이고(타격 순간), 곧바로 붉은 가장자리로 바뀐다. 화면 전체를 분홍으로 덮지 않는다.
                float punch = Mathf.Clamp01((hurtFlash - 0.72f) / 0.28f);
                if (punch > 0f)
                {
                    DrawRect(new Rect(0f, 0f, w, h), new Color(1f, 1f, 1f, 0.34f * punch));
                }

                EnsureVignette();
                GUI.DrawTexture(new Rect(0f, 0f, w, h), vignetteTexture, ScaleMode.StretchToFill, true, 0f, new Color(0.95f, 0.06f, 0.05f, hurtFlash * 0.7f), 0f, 0f);
            }
        }

        static Texture2D vignetteTexture;

        /// <summary>가운데는 투명하고 가장자리로 갈수록 진해지는 부드러운 비네트. 피격 때 붉게 칠한다.</summary>
        static void EnsureVignette()
        {
            if (vignetteTexture != null)
            {
                return;
            }

            const int size = 128;
            vignetteTexture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float ny = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx * 0.9f + ny * ny);
                    float alpha = Mathf.Clamp01((r - 0.45f) / 0.85f);
                    vignetteTexture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * alpha * 0.85f));
                }
            }

            vignetteTexture.Apply();
        }

        static Texture2D shadeTexture;

        /// <summary>화면 아래쪽을 살짝 어둡게 눌러서 큰 땅 타일의 무게감을 줄이고 시선을 가운데로 모은다.</summary>
        static void DrawBottomShade(float w, float h)
        {
            const float height = 260f;
            if (shadeTexture == null)
            {
                // 세로 1픽셀 폭의 부드러운 그라데이션. 조각을 겹쳐 그리면 줄무늬가 생기므로 텍스처 한 장으로 그린다.
                const int steps = 128;
                shadeTexture = new Texture2D(1, steps, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                for (int i = 0; i < steps; i++)
                {
                    float t = i / (steps - 1f);
                    float alpha = Mathf.Pow(1f - t, 1.8f) * 0.42f;
                    shadeTexture.SetPixel(0, i, new Color(0.03f, 0.07f, 0.15f, alpha));
                }

                shadeTexture.Apply();
            }

            GUI.DrawTexture(new Rect(0f, h - height, w, height), shadeTexture, ScaleMode.StretchToFill, true);
        }

        void DrawHint(float w, float h)
        {
            // 조작 안내는 처음 7초만 보여 주고 2초에 걸쳐 사라진다. (3초 뒤부터 나타나서 시작 연출과 겹치지 않는다)
            float alpha = Mathf.Clamp01(1f - (Time.timeSinceLevelLoad - 7f) / 2f) * Mathf.Clamp01((Time.timeSinceLevelLoad - 2.4f) * 2f);
            if (alpha <= 0f || stage.IsCleared || stage.IsGameOver)
            {
                return;
            }

            const string text = "← →  MOVE      SHIFT  RUN      SPACE  JUMP";
            float width = 640f;
            var rect = new Rect(w * 0.5f - width * 0.5f, h - Margin - 52f, width, 52f);
            Panel(rect, 0.9f * alpha);
            Label(rect, text, hint, Color.white, TextAnchor.MiddleCenter, alpha);
        }

        void DrawIntro(float w, float h)
        {
            float t = Time.timeSinceLevelLoad;
            if (t > 2.4f || stage.IsCleared || stage.IsGameOver)
            {
                return;
            }

            float fade = Mathf.Clamp01(Mathf.Min(t * 4f, (2.4f - t) * 2.5f));
            float slide = (1f - Mathf.Clamp01(t * 3f)) * 60f;
            // 배경이 연두색이라 글자 뒤에 어두운 띠를 깔아 대비를 확보한다.
            Panel(new Rect(w * 0.5f - 470f, h * 0.36f - 96f + slide, 940f, 232f), fade);
            Label(new Rect(0f, h * 0.36f - 70f + slide, w, 120f), $"WORLD {stage.StageName}", banner, Color.white, TextAnchor.MiddleCenter, fade);
            Label(new Rect(0f, h * 0.36f + 50f + slide, w, 60f), "GET READY!", value, Gold, TextAnchor.MiddleCenter, fade);
        }

        void DrawBanner(float w, float h)
        {
            DrawIntro(w, h);
            if (!stage.IsCleared && !stage.IsGameOver)
            {
                return;
            }

            float fade = Mathf.Clamp01(clearTime * 2.5f);
            // 화면 전체를 어둡게 덮지 않고, 글자 뒤에만 부드러운 띠를 깔아서 꽃가루가 또렷하게 보이게 한다.
            DrawRect(new Rect(0f, 0f, w, h), new Color(0.03f, 0.06f, 0.14f, 0.14f * fade));
            Panel(new Rect(w * 0.5f - 540f, h * 0.42f - 150f, 1080f, 350f), fade);
            float pop = 1f + Mathf.Max(0f, 1f - clearTime * 3f) * 0.35f;
            var old = GUI.matrix;
            GUIUtility.ScaleAroundPivot(new Vector2(pop, pop), new Vector2(w * 0.5f, h * 0.42f));

            if (stage.IsCleared)
            {
                Label(new Rect(0f, h * 0.42f - 80f, w, 160f), "STAGE CLEAR!", banner, Gold, TextAnchor.MiddleCenter, fade);
                Label(new Rect(0f, h * 0.42f + 70f, w, 60f), $"SCORE  {stage.Score:000000}", value, Color.white, TextAnchor.MiddleCenter, fade);
            }
            else
            {
                Label(new Rect(0f, h * 0.42f - 80f, w, 160f), "GAME OVER", banner, new Color(1f, 0.55f, 0.5f), TextAnchor.MiddleCenter, fade);
                Label(new Rect(0f, h * 0.42f + 70f, w, 60f), "R 키를 눌러 다시 시작", hint, Cream, TextAnchor.MiddleCenter, fade);
            }

            GUI.matrix = old;
        }

        // ---------- 그리기 도우미 ----------

        static void DrawRect(Rect rect, Color color, float radius = 0f)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, Vector4.zero, new Vector4(radius, radius, radius, radius));
        }

        static void Panel(Rect rect, float alphaScale = 1f)
        {
            var shadow = new Rect(rect.x + 1f, rect.y + 5f, rect.width, rect.height);
            DrawRect(shadow, new Color(0f, 0f, 0f, 0.35f * alphaScale), 22f);
            var rim = new Rect(rect.x - 3f, rect.y - 3f, rect.width + 6f, rect.height + 6f);
            DrawRect(rim, new Color(PanelRim.r, PanelRim.g, PanelRim.b, PanelRim.a * alphaScale), 24f);
            DrawRect(rect, new Color(PanelColor.r, PanelColor.g, PanelColor.b, PanelColor.a * alphaScale), 21f);
            // 위쪽에 얇은 하이라이트를 깔아서 납작한 상자가 아니라 반들거리는 장난감 판처럼 보이게 한다.
            DrawRect(new Rect(rect.x + 10f, rect.y + 5f, rect.width - 20f, 5f), new Color(1f, 1f, 1f, 0.2f * alphaScale), 3f);
        }

        static void DrawCoinIcon(Rect rect)
        {
            DrawRect(new Rect(rect.x + 2f, rect.y + 4f, rect.width, rect.height), new Color(0f, 0f, 0f, 0.3f), rect.width * 0.5f);
            DrawRect(rect, new Color(0.78f, 0.52f, 0.05f), rect.width * 0.5f);
            var mid = new Rect(rect.x + 4f, rect.y + 4f, rect.width - 8f, rect.height - 8f);
            DrawRect(mid, Gold, mid.width * 0.5f);
            var inner = new Rect(rect.x + 14f, rect.y + 14f, rect.width - 28f, rect.height - 28f);
            DrawRect(inner, new Color(1f, 0.93f, 0.55f), inner.width * 0.5f);
            var core = new Rect(rect.x + 20f, rect.y + 20f, rect.width - 40f, rect.height - 40f);
            DrawRect(core, new Color(0.98f, 0.76f, 0.15f), core.width * 0.5f);
        }

        void DrawCapIcon(Rect rect)
        {
            DrawRect(new Rect(rect.x + 2f, rect.y + 4f, rect.width, rect.height), new Color(0f, 0f, 0f, 0.3f), rect.width * 0.5f);
            DrawRect(rect, new Color(0.78f, 0.08f, 0.1f), rect.width * 0.5f);
            var mid = new Rect(rect.x + 4f, rect.y + 4f, rect.width - 8f, rect.height - 8f);
            DrawRect(mid, new Color(0.95f, 0.18f, 0.2f), mid.width * 0.5f);
            var letter = new Rect(rect.x + 15f, rect.y + 15f, rect.width - 30f, rect.height - 30f);
            DrawRect(letter, Color.white, letter.width * 0.5f);
            Label(rect, "M", small, new Color(0.85f, 0.1f, 0.12f), TextAnchor.MiddleCenter, 1f, false);
        }

        void Label(Rect rect, string text, GUIStyle style, Color color, TextAnchor anchor = TextAnchor.UpperLeft, float alpha = 1f, bool outline = true)
        {
            var prevAnchor = style.alignment;
            style.alignment = anchor;
            if (outline)
            {
                var shadow = new Color(Shadow.r, Shadow.g, Shadow.b, Shadow.a * alpha);
                style.normal.textColor = shadow;
                float o = style.fontSize >= 60 ? 4f : 2.5f;
                GUI.Label(new Rect(rect.x + o, rect.y + o, rect.width, rect.height), text, style);
                GUI.Label(new Rect(rect.x - o * 0.6f, rect.y, rect.width, rect.height), text, style);
                GUI.Label(new Rect(rect.x + o * 0.6f, rect.y - o * 0.6f, rect.width, rect.height), text, style);
            }

            style.normal.textColor = new Color(color.r, color.g, color.b, color.a * alpha);
            GUI.Label(rect, text, style);
            style.alignment = prevAnchor;
        }

        void EnsureStyles()
        {
            if (small != null)
            {
                return;
            }

            // 실제 빌드에서 확실히 그려지는 글꼴만 쓴다. ("Segoe UI Black" 같은 굵은 글꼴 이름은 빌드에서 글자가 비어 버렸다.)
            // 장난감 같은 두툼한 느낌은 굵은 스타일과 두꺼운 외곽선으로 낸다.
            font = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Malgun Gothic", "Arial" }, 32);
            small = new GUIStyle { font = font, fontSize = 24, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperLeft };
            value = new GUIStyle { font = font, fontSize = 48, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperLeft };
            banner = new GUIStyle { font = font, fontSize = 120, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            hint = new GUIStyle { font = font, fontSize = 28, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        }
    }
}
