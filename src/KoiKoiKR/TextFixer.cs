using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KoiKoiKR
{
    /// <summary>
    /// 화면에 있는 모든 uGUI Text를 맑은 고딕에 맞게 보정한다.
    ///  1) 아직 게임 원래 폰트(FOT-Skip Pro 등)를 쓰는 Text → 한글 폰트로 교체
    ///     (로딩 팁·일부 메뉴는 UtilText.GetFont를 거치지 않아 폰트가 안 바뀜)
    ///  2) 줄 간격 보정: 원래 폰트는 줄 높이가 2.00em, 맑은 고딕은 1.33em이라
    ///     게임이 정해 둔 lineSpacing 그대로면 줄이 붙어 보인다 → 배율(기본 1.5)을 곱해 원래 간격 유지
    ///  3) alignByGeometry = true: 맑은 고딕은 ascent가 커서 글자가 아래로 처짐 → 글자 모양 기준으로 가운데 정렬
    ///     (게임이 중국어 폰트에 쓰는 것과 같은 방식)
    /// 게임이 lineSpacing을 다시 설정하면(값이 우리가 넣은 값과 다르면) 다시 보정한다.
    /// </summary>
    internal sealed class TextFixer : MonoBehaviour
    {
        private static TextFixer _instance;
        private static readonly Dictionary<int, float> Applied = new Dictionary<int, float>();
        private static readonly HashSet<string> LoggedFonts = new HashSet<string>();

        internal static Font KoreanFont;
        internal static readonly HashSet<Font> GameFonts = new HashSet<Font>();
        internal static float LineSpacingScale = 1.5f;
        internal static bool AlignByGeometry = true;

        private float _next;
        private const float Interval = 0.1f;

        internal static void Ensure()
        {
            if (_instance != null) return;
            var go = new GameObject("KoiKoiKR.TextFixer");
            go.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<TextFixer>();
            Canvas.willRenderCanvases += OnWillRenderCanvases;
            Log.Info("텍스트 보정 시작: 줄 간격 ×" + LineSpacingScale + ", 글자 모양 기준 정렬 " + (AlignByGeometry ? "ON" : "OFF"));
        }

        // 화면을 그리기 직전에 (최대 0.1초마다) 훑는다 → 새로 나온 텍스트도 거의 바로 보정된다.
        private static void OnWillRenderCanvases()
        {
            if (_instance == null || KoreanFont == null) return;
            float now = Time.unscaledTime;
            if (now < _instance._next) return;
            _instance._next = now + Interval;
            try
            {
                foreach (var t in FindObjectsOfType<Text>()) Fix(t);
                foreach (var m in FindObjectsOfType<TextMesh>()) FixMesh(m);
            }
            catch (System.Exception e) { Log.Error("텍스트 보정", e); }
        }

        internal static void Fix(Text t)
        {
            if (t == null || KoreanFont == null) return;
            var f = t.font;
            if (f != KoreanFont)
            {
                if (f == null || !IsGameFont(f)) return;
                if (LoggedFonts.Add(f.name)) Log.Info("게임 원래 폰트 → 한글 폰트로 교체 대상: " + f.name);
                t.font = KoreanFont;
            }
            int id = t.GetInstanceID();
            float done;
            if (Applied.TryGetValue(id, out done) && Mathf.Approximately(done, t.lineSpacing)) return;
            float v = t.lineSpacing * LineSpacingScale;
            t.lineSpacing = v;
            t.alignByGeometry = AlignByGeometry;
            Applied[id] = v;
        }

        /// <summary>
        /// 컬렉션 설명·지도 설명 등은 uGUI Text가 아니라 3D TextMesh다. 게임이 한글 폰트(UtilText.GetFont)를
        /// 넣은 TextMesh의 lineSpacing(예: 0.65)도 같은 배율로 넓혀 줄이 겹치지 않게 한다.
        /// </summary>
        internal static void FixMesh(TextMesh m)
        {
            if (m == null || KoreanFont == null || m.font != KoreanFont) return;
            int id = m.GetInstanceID();
            float done;
            if (Applied.TryGetValue(id, out done) && Mathf.Approximately(done, m.lineSpacing)) return;
            float v = m.lineSpacing * LineSpacingScale;
            m.lineSpacing = v;
            Applied[id] = v;
        }

        private static bool IsGameFont(Font f)
        {
            if (GameFonts.Contains(f)) return true;
            var n = f.name ?? "";
            // UtilText.GetFont가 돌려주던 언어별 폰트 (Addressables Font_JP/ZHHans/ZHHant)
            return n.StartsWith("FOT-") || n.StartsWith("MYingHei");
        }
    }
}
