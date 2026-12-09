using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using sv08;
using UnityEngine;
using UnityEngine.UI;

namespace KoiKoiKR
{
    /// <summary>실제 기능 구현. Hooks에서만 호출된다.</summary>
    internal static class Mod
    {
        private static Config _cfg;
        private static Translations _tr;
        private static Font _font;
        private static bool _fontTried;
        private static bool _scenarioLogged;
        private static readonly HashSet<int> PatchedNameLists = new HashSet<int>();

        internal static void Init()
        {
            _cfg = Config.Load(Path.Combine(Log.DataDir, "KoiKoiKR.ini"));
            try
            {
                _tr = Translations.Load(Log.DataDir);
                Log.Info("번역 로드: 대사 " + _tr.Lines.Count + "줄, 이름 시트 " + _tr.Names.Count + "개 (" +
                         string.Join(", ", _tr.Names.Select(kv => kv.Key + " " + kv.Value.Count).ToArray()) + "), 표 " +
                         _tr.Tables.Count + "개 (" +
                         string.Join(", ", _tr.Tables.Select(kv => kv.Key + " " + kv.Value.Count).ToArray()) + ")");
            }
            catch (Exception e)
            {
                _tr = new Translations();
                Log.Error("번역 파일 읽기 실패 → 원문 그대로", e);
            }
            try { ApplyDisplay(); }
            catch (Exception e) { Log.Error("화면 설정 적용 실패", e); }
        }

        /// <summary>
        /// Non-VR판 전용 화면 모드·해상도 (ini [NonVR]). VR판은 건드리지 않는다. 게임 코드는 해상도를 건드리지 않고 Unity가
        /// 레지스트리에 저장한 값을 쓰므로, 여기서 ini 값과 다를 때만 SetResolution 한다.
        /// Unity가 그 값을 저장하므로 다음 실행부터는 처음부터 그 화면으로 뜬다.
        /// </summary>
        private static void ApplyDisplay()
        {
            bool vr = Application.dataPath.EndsWith("KoiKoiMonogatariVR_Data", StringComparison.OrdinalIgnoreCase);
            if (vr) return;
            var native = Screen.currentResolution;
            int w = _cfg.Width, h = _cfg.Height;
            if (w <= 0 || h <= 0)
            {
                if (_cfg.FullScreen) { w = native.width; h = native.height; }
                else { w = 1280; h = 720; }
            }
            if (native.width > 0 && native.height > 0 && (w > native.width || h > native.height))
            {
                // 모니터보다 크면 비율을 유지한 채 모니터에 맞춘다.
                float s = Mathf.Min((float)native.width / w, (float)native.height / h);
                w = Mathf.RoundToInt(w * s);
                h = Mathf.RoundToInt(h * s);
            }
            var mode = _cfg.FullScreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            if (Screen.fullScreenMode == mode && Screen.width == w && Screen.height == h)
            {
                Log.Info("화면 설정 그대로: " + w + "x" + h + " " + mode);
                return;
            }
            Log.Info("화면 설정 적용: " + Screen.width + "x" + Screen.height + " " + Screen.fullScreenMode + " → " + w + "x" + h + " " + mode);
            Screen.SetResolution(w, h, mode);
        }

        internal static Dictionary<string, ScenarioTextList.ParamFromLang> OnScenario(Dictionary<string, ScenarioTextList.ParamFromLang> d)
        {
            if (d == null || !_cfg.ReplaceText || _tr.Lines.Count == 0) return d;
            int n = 0;
            foreach (var kv in d)
            {
                string ko;
                if (kv.Value != null && _tr.Lines.TryGetValue(kv.Key, out ko)) { kv.Value.Text = ko; n++; }
            }
            if (!_scenarioLogged) { _scenarioLogged = true; Log.Info("대사 교체: " + n + " / " + d.Count + " (이후 호출은 기록 생략)"); }
            return d;
        }

        /// <summary>ID → 문자열 표(조작 안내·로딩 팁). 번역이 없으면 원래 값.</summary>
        internal static string OnTableText(string table, string id, string result)
        {
            if (id == null || !_cfg.ReplaceText) return result;
            Dictionary<string, string> map;
            string ko;
            if (_tr.Tables.TryGetValue(table, out map) && map.TryGetValue(id, out ko)) return ko;
            return result;
        }

        private static bool _mosaicLogged;

        internal static bool OnNeedsMosaic(bool result, ID_Character id)
        {
            if (_cfg.CensorMark) return result;
            if (result && !_mosaicLogged) { _mosaicLogged = true; Log.Info("가림 마크 숨김 (CensorMark = false)"); }
            return false;
        }

        internal static NameTextList OnNames(NameTextList l)
        {
            if (l == null || !_cfg.ReplaceText || _tr.Names.Count == 0) return l;
            // Resources.Load는 같은 인스턴스를 돌려주므로 한 번만 덮어쓴다.
            if (!PatchedNameLists.Add(l.GetInstanceID())) return l;
            int n = 0;
            foreach (var sheet in l.sheets)
            {
                Dictionary<string, string> map;
                if (sheet == null || !_tr.Names.TryGetValue(sheet.name, out map)) continue;
                foreach (var p in sheet.list)
                {
                    string ko;
                    if (p == null || string.IsNullOrEmpty(p.ID) || !map.TryGetValue(p.ID, out ko)) continue;
                    // 게임 언어 설정과 상관없이 한국어가 나오도록 모든 언어 칸을 덮어쓴다.
                    p.ja = ko; p.en = ko; p.zh_CN = ko; p.zh_TW = ko; p.ko = ko;
                    n++;
                }
            }
            Log.Info("이름·UI 교체: " + n + "개");
            return l;
        }

        internal static bool ReplaceText { get { return _cfg == null || _cfg.ReplaceText; } }

        internal static Font OnFont(Font f)
        {
            if (!_fontTried)
            {
                _fontTried = true;
                _font = CreateKoreanFont();
                if (_font != null)
                {
                    TextFixer.KoreanFont = _font;
                    TextFixer.LineSpacingScale = _cfg.LineSpacingScale;
                    TextFixer.AlignByGeometry = _cfg.AlignByGeometry;
                    TextFixer.Ensure();
                }
            }
            if (f != null && f != _font) TextFixer.GameFonts.Add(f);
            return _font != null ? _font : f;
        }

        private static Font CreateKoreanFont()
        {
            var installed = new HashSet<string>(Font.GetOSInstalledFontNames(), StringComparer.OrdinalIgnoreCase);
            Log.Info("OS 폰트 " + installed.Count + "개 중 관련: " +
                     string.Join(" | ", installed.Where(n => n.IndexOf("Malgun", StringComparison.OrdinalIgnoreCase) >= 0
                                                          || n.IndexOf("맑은", StringComparison.Ordinal) >= 0).ToArray()));
            var names = new List<string>();
            foreach (var n in new[] { _cfg.Font }.Concat(_cfg.FallbackOSFonts))
                if (installed.Contains(n) && !names.Contains(n)) names.Add(n);
            if (names.Count == 0)
            {
                Log.Info("쓸 수 있는 한글 폰트가 없음 → 게임 원래 폰트 사용");
                return null;
            }
            var font = Font.CreateDynamicFontFromOSFont(names.ToArray(), _cfg.FontSize);
            Log.Info("폰트 생성: " + string.Join(" → ", names.ToArray()));
            return font;
        }

        /// <summary>UtilText.SetTextStyle이 일본어용 줄 간격(0.72)을 넣은 직후 바로 보정.</summary>
        internal static void OnTextStyle(Text t) { TextFixer.Fix(t); }

        internal static void OnTextMover(TextMover m) { }

        /// <summary>
        /// VR판 대사창 높이 조정. TalkTextController는 TextMover와 같은 오브젝트에 있어서
        /// 컨트롤러 자체를 옮기면 TextMover.Update가 매 프레임 덮어쓴다.
        /// 그래서 대사창 원본(talkTextBases, 컨트롤러의 자식)을 옮긴다. 대사가 뜰 때마다
        /// 원본을 복제하며 원본의 로컬 위치를 그대로 쓰므로, Start에서 한 번만 옮기면 된다.
        /// </summary>
        internal static void OnTalkStart(TalkTextController c)
        {
            if (c == null) return;
            var mover = c.GetComponentInParent<TextMover>();
            if (mover == null) mover = UnityEngine.Object.FindObjectOfType<TextMover>();
            bool vr = Application.dataPath.EndsWith("KoiKoiMonogatariVR_Data", StringComparison.OrdinalIgnoreCase);
            var bases = c.GetComponentsInChildren<TalkTextView>(true);
            if (bases.Length == 0) { Log.Info("대사창 원본을 찾지 못함 → 위치 그대로"); return; }
            string before = DescribePos(mover, bases[0].transform);
            if (!vr || Mathf.Approximately(_cfg.TalkRaise, 0f))
            {
                Log.Info("대사창 위치 그대로 (vr=" + vr + ", TalkRaise=" + _cfg.TalkRaise + ") " + before);
                return;
            }
            var delta = Vector3.up * _cfg.TalkRaise;
            foreach (var v in bases)
            {
                var t = v.transform;
                t.localPosition += t.parent != null ? t.parent.InverseTransformVector(delta) : delta;
            }
            Log.Info("대사창 위로 " + _cfg.TalkRaise.ToString("0.###") + "m 이동 (원본 " + bases.Length + "개): " + before + " → " + DescribePos(mover, bases[0].transform));
        }

        /// <summary>
        /// VR판 선택지 높이 조정. 선택지는 ChoiceTextController의 자식으로 복제되고, 위치는
        /// 컨트롤러가 가진 좌표표(position1~4, 로컬 좌표)에서 가져온다. Start에서 VR 좌표표를
        /// 채우는 SetPosition 직후에 표 자체를 올려 두면 이후 모든 선택지(다시 표시 포함)에 적용된다.
        /// </summary>
        internal static void OnChoicePosition(ChoiceTextController c)
        {
            if (c == null) return;
            bool vr = Application.dataPath.EndsWith("KoiKoiMonogatariVR_Data", StringComparison.OrdinalIgnoreCase);
            float raise = _cfg.ChoiceRaise;
            if (!vr || Mathf.Approximately(raise, 0f))
            {
                Log.Info("선택지 위치 그대로 (vr=" + vr + ", ChoiceRaise=" + raise + ")");
                return;
            }
            if (!RaisedChoiceControllers.Add(c.GetInstanceID())) return;
            var delta = c.transform.InverseTransformVector(Vector3.up * raise);
            int n = 0;
            foreach (var name in new[] { "position1", "position2", "position3", "position4" })
            {
                // 게임 쪽 private 필드. 배열 내용만 고치므로 참조만 읽어 온다.
                var f = typeof(ChoiceTextController).GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                var arr = f != null ? f.GetValue(c) as Vector3[] : null;
                if (arr == null) { Log.Info("선택지 좌표표 없음: " + name); continue; }
                for (int i = 0; i < arr.Length; i++) { arr[i] += delta; n++; }
            }
            Log.Info("선택지 위로 " + raise.ToString("0.###") + "m 이동 (좌표 " + n + "개, 로컬 " + delta.ToString("F3") + ")");
        }

        private static readonly HashSet<int> RaisedChoiceControllers = new HashSet<int>();

        /// <summary>TextMover 기준(미터) 위치와 내려다보는 각도. 값 조정용 기록.</summary>
        private static string DescribePos(TextMover mover, Transform target)
        {
            if (mover == null || target == null) return "";
            var rel = target.position - mover.transform.position;
            if (mover.CameraVR != null)
            {
                var cam = mover.CameraVR.transform.position;
                var d = target.position - cam;
                float horiz = new Vector2(d.x, d.z).magnitude;
                float deg = Mathf.Atan2(d.y, horiz) * Mathf.Rad2Deg;
                return "(기준점 대비 위아래 " + rel.y.ToString("0.000") + "m, 카메라 대비 " + deg.ToString("0.0") + "°)";
            }
            return "(기준점 대비 위아래 " + rel.y.ToString("0.000") + "m)";
        }
    }
}
