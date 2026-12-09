using System;
using System.IO;
using System.Reflection;
using sv08;
using UnityEngine;
using UnityEngine.UI;

namespace KoiKoiKR
{
    /// <summary>
    /// 타이틀 화면 (TitleScript.Start 직후, VR·NonVR 공통).
    ///  (타이틀 로고는 원본 그대로 둔다 — 사용자 결정 2026-12-08)
    ///  1) 왼쪽 아래 퍼블리셔 로고 숨김
    ///  2) 비워진 왼쪽 아래 자리에 패치 정보 2줄 표시
    ///  3) 타이틀 전 주의 화면 그림을 한글판(data/warning_ko.png, 글자만 새로 그린 그림)으로 교체
    /// 타이틀 애니메이션은 각 요소의 색(투명도)만 바꾸고 위치는 건드리지 않는다.
    /// 새로 넣은 패치 정보 글자는 애니메이션 대상이 아니므로 저작권 문구의 색을 매 프레임 따라간다.
    /// </summary>
    internal static class TitleScreen
    {
        /// <summary>빌드 버전(InformationalVersion, 예: v261208)을 패처 프로그램과 같은 값으로 쓴다.</summary>
        internal static string PatchInfoText
        {
            get
            {
                var a = (AssemblyInformationalVersionAttribute)Attribute.GetCustomAttribute(typeof(TitleScreen).Assembly, typeof(AssemblyInformationalVersionAttribute));
                var v = a != null && !string.IsNullOrEmpty(a.InformationalVersion) ? a.InformationalVersion : "";
                return ("한글패치 " + v).TrimEnd() + "\nby Gideon";
            }
        }
        private const string PatchInfoName = "KoiKoiKR_PatchInfo";
        /// <summary>게임 타이틀 화면 배치의 기준 해상도 (로고·저작권 문구가 중앙에서 이 크기 기준 픽셀 거리에 놓임).</summary>
        internal const float RefWidth = 1920f, RefHeight = 1080f;

        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static T Get<T>(object o, string field) where T : class
        {
            var f = o.GetType().GetField(field, Any);
            return f != null ? f.GetValue(o) as T : null;
        }

        private static void Set(object o, string field, object value)
        {
            var f = o.GetType().GetField(field, Any);
            if (f != null) f.SetValue(o, value);
        }

        internal static void Apply(TitleScript ts)
        {
            if (ts == null) return;

            // 주의 화면: Start가 언어별 그림을 attensionImg에 골라 두고, 나중에 ChangeImg가 이 값을 화면에 띄운다.
            if (Mod.ReplaceText)
            {
                var warn = LoadSprite("warning_ko.png");
                if (warn != null) { Set(ts, "attensionImg", warn); Log.Info("주의 화면 → 한글"); }
            }
            var publisher = Get<Image>(ts, "publisherLogoImg");
            var copyright = Get<Text>(ts, "copyrightText");

            Vector3 oldPos = Vector3.zero;
            RectTransform pubRt = publisher != null ? publisher.rectTransform : null;
            if (pubRt != null)
            {
                oldPos = pubRt.localPosition;
                // 오른쪽으로 옮기면 3D 캐릭터에 가려지므로 퍼블리셔 로고는 숨긴다 (사용자 결정 2026-12-08).
                // 애니메이션은 색만 바꾸므로 오브젝트를 꺼 두면 다시 켜지지 않는다.
                publisher.gameObject.SetActive(false);
                Log.Info("퍼블리셔 로고 숨김");
            }
            else Log.Info("퍼블리셔 로고를 찾지 못함 → 그대로");

            if (copyright != null && pubRt != null) AddPatchInfo(copyright, pubRt, oldPos);
            else Log.Info("패치 정보 자리를 찾지 못함 (copyright=" + (copyright != null) + ")");
        }

        private static Sprite _warningSprite;
        private static bool _warningTried;

        private static Sprite LoadSprite(string file)
        {
            if (_warningTried) return _warningSprite;
            _warningTried = true;
            var path = Path.Combine(Log.DataDir, file);
            if (!File.Exists(path)) { Log.Info(file + " 없음 → 원래 그림"); return null; }
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!ImageConversion.LoadImage(tex, File.ReadAllBytes(path), true)) { Log.Info(file + " 읽기 실패 → 원래 그림"); return null; }
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
            _warningSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            _warningSprite.name = "KoiKoiKR_" + Path.GetFileNameWithoutExtension(file);
            _warningSprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return _warningSprite;
        }

        private static Material _onTopMaterial;

        /// <summary>UI 기본 셰이더의 깊이 검사(unity_GUIZTestMode)를 끈 재질을 쓴다.</summary>
        private static void DrawOnTop(Graphic g)
        {
            if (g == null) return;
            if (_onTopMaterial == null)
            {
                _onTopMaterial = new Material(g.material != null ? g.material : Graphic.defaultGraphicMaterial);
                _onTopMaterial.name = "KoiKoiKR_UIOnTop";
                _onTopMaterial.SetInt("unity_GUIZTestMode", (int)UnityEngine.Rendering.CompareFunction.Always);
                _onTopMaterial.hideFlags = HideFlags.DontUnloadUnusedAsset;
            }
            g.material = _onTopMaterial;
        }

        private static void AddPatchInfo(Text copyright, RectTransform pubRt, Vector3 pubOldPos)
        {
            var parent = pubRt.parent;
            var old = parent.Find(PatchInfoName);
            if (old != null) UnityEngine.Object.Destroy(old.gameObject);

            // 저작권 문구를 복제하면 테두리(Outline)·재질이 그대로 따라온다.
            var go = UnityEngine.Object.Instantiate(copyright.gameObject, parent, false);
            go.name = PatchInfoName;
            var t = go.GetComponent<Text>();
            var rt = (RectTransform)go.transform;

            // 퍼블리셔 로고가 있던 자리. 게임은 로고를 화면 중앙에서 고정 픽셀 거리(1920x1080 기준)에 두므로
            // 해상도가 다르면 로고 자리가 화면 안쪽으로 들어오거나(1440p) 화면 밖으로 나간다(720p 창모드).
            // 그래서 1080p에서의 자리를 화면 비율(anchor)로 바꿔 어느 해상도·창 크기에서도 왼쪽 아래 같은 자리에 둔다.
            float w = pubRt.rect.width * pubRt.localScale.x;
            float h = pubRt.rect.height * pubRt.localScale.y;
            float pubLeft = pubOldPos.x - pubRt.pivot.x * w;
            float pubBottom = pubOldPos.y - pubRt.pivot.y * h;
            var at = new Vector2(Mathf.Clamp01((pubLeft + RefWidth / 2f) / RefWidth), Mathf.Clamp01((pubBottom + RefHeight / 2f) / RefHeight));
            rt.anchorMin = at;
            rt.anchorMax = at;
            rt.pivot = new Vector2(0f, 0f);
            rt.localScale = Vector3.one;
            rt.anchoredPosition3D = new Vector3(0f, 0f, pubOldPos.z);

            t.text = PatchInfoText;
            t.alignment = TextAnchor.MiddleLeft;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = false;
            int baseFont = Mathf.Max(copyright.fontSize + 4, Mathf.RoundToInt(h * 0.25f));
            if (TextFixer.KoreanFont != null) t.font = TextFixer.KoreanFont;
            // TextFixer가 줄 간격에 배율을 곱하므로 미리 나눠 둔다 → 결과 1.0
            t.lineSpacing = 1f / Mathf.Max(0.3f, TextFixer.LineSpacingScale);

            DrawOnTop(t);
            var sync = go.AddComponent<FollowColor>();
            sync.Source = copyright;
            sync.Target = t;
            sync.BaseFontSize = baseFont;
            sync.BaseSize = new Vector2(Mathf.Max(420f, w * 2f), h);
            sync.LateUpdate();
            Log.Info("패치 정보 표시: 1080p 기준 글자 크기 " + baseFont + ", 화면 비율 위치 " + at.ToString("F3"));
        }
    }

    /// <summary>
    /// 원본 글자(애니메이션으로 서서히 나타남)의 색·투명도를 그대로 따라간다.
    /// 글자 크기·영역은 1080p 기준값을 화면(부모) 높이에 맞춰 키우거나 줄인다 (창 크기가 바뀌어도 따라감).
    /// </summary>
    internal sealed class FollowColor : MonoBehaviour
    {
        internal Graphic Source;
        internal Graphic Target;
        internal int BaseFontSize;
        internal Vector2 BaseSize;
        private float _scale = -1f;

        internal void LateUpdate()
        {
            if (Source == null || Target == null) return;
            var parent = Target.rectTransform.parent as RectTransform;
            float k = parent != null && parent.rect.height > 0f ? parent.rect.height / TitleScreen.RefHeight : 1f;
            if (!Mathf.Approximately(k, _scale))
            {
                _scale = k;
                var text = Target as Text;
                if (text != null && BaseFontSize > 0) text.fontSize = Mathf.Max(12, Mathf.RoundToInt(BaseFontSize * k));
                if (BaseSize != Vector2.zero) Target.rectTransform.sizeDelta = BaseSize * k;
            }
            if (Target.color != Source.color) Target.color = Source.color;
            bool on = Source.isActiveAndEnabled;
            if (Target.enabled != on) Target.enabled = on;
        }
    }
}
