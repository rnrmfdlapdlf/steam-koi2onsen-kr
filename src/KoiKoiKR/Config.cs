using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace KoiKoiKR
{
    /// <summary>KoiKoiKR.ini (UTF-8). 없으면 기본값으로 만든다. 모르는 키는 무시.</summary>
    internal sealed class Config
    {
        public string Font = "Malgun Gothic";
        public string[] FallbackOSFonts = { "Yu Gothic" };
        public int FontSize = 32;
        public bool ReplaceText = true;
        public float LineSpacingScale = 1.5f;
        public bool AlignByGeometry = true;
        public bool CensorMark = false;
        /// <summary>VR판 대사창을 원래 위치보다 얼마나 올릴지 (m). 0 = 원래대로.</summary>
        public float TalkRaise = 0.25f;
        /// <summary>VR판 선택지를 원래 위치보다 얼마나 올릴지 (m). ini에 없으면 TalkRaise와 같게.</summary>
        public float ChoiceRaise = float.NaN;
        /// <summary>Non-VR판 전체화면 여부. false = 창모드.</summary>
        public bool FullScreen = true;
        /// <summary>Non-VR판 해상도. 0 = 자동 (전체화면은 모니터 해상도, 창모드는 1280x720).</summary>
        public int Width = 0;
        public int Height = 0;

        public static Config Load(string path)
        {
            var c = new Config();
            try
            {
                if (!File.Exists(path)) File.WriteAllText(path, ConfigDefaults.Text, new UTF8Encoding(false));
                foreach (var raw in File.ReadAllLines(path, Encoding.UTF8))
                {
                    var line = raw.Trim();
                    if (line.Length == 0 || line[0] == ';' || line[0] == '#' || line[0] == '[') continue;
                    var i = line.IndexOf('=');
                    if (i <= 0) continue;
                    var key = line.Substring(0, i).Trim();
                    var val = line.Substring(i + 1).Trim();
                    var sc = val.IndexOf(" ;", StringComparison.Ordinal);
                    if (sc >= 0) val = val.Substring(0, sc).Trim();
                    switch (key)
                    {
                        case "Font": c.Font = val; break;
                        case "FallbackOSFonts": c.FallbackOSFonts = SplitList(val); break;
                        case "LineSpacingScale":
                            float ls;
                            if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out ls) && ls > 0.3f && ls < 4f)
                                c.LineSpacingScale = ls;
                            break;
                        case "TalkRaise":
                            float tr;
                            if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out tr) && tr > -1f && tr < 1f)
                                c.TalkRaise = tr;
                            break;
                        case "ChoiceRaise":
                            float cr;
                            if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out cr) && cr > -1f && cr < 1f)
                                c.ChoiceRaise = cr;
                            break;
                        case "FullScreen": c.FullScreen = !val.Equals("false", StringComparison.OrdinalIgnoreCase); break;
                        case "Width":
                            int ww;
                            if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out ww) && (ww == 0 || (ww >= 640 && ww <= 7680)))
                                c.Width = ww;
                            break;
                        case "Height":
                            int wh;
                            if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out wh) && (wh == 0 || (wh >= 360 && wh <= 4320)))
                                c.Height = wh;
                            break;
                        case "CensorMark": c.CensorMark = !val.Equals("false", StringComparison.OrdinalIgnoreCase); break;
                        case "AlignByGeometry": c.AlignByGeometry = !val.Equals("false", StringComparison.OrdinalIgnoreCase); break;
                        case "ReplaceText": c.ReplaceText = !val.Equals("false", StringComparison.OrdinalIgnoreCase); break;
                    }
                }
            }
            catch (Exception e) { Log.Error("설정 파일 읽기 실패, 기본값 사용", e); }
            if (float.IsNaN(c.ChoiceRaise)) c.ChoiceRaise = c.TalkRaise;
            return c;
        }

        private static string[] SplitList(string v)
        {
            var list = new List<string>();
            foreach (var p in v.Split(','))
                if (p.Trim().Length > 0) list.Add(p.Trim());
            return list.ToArray();
        }
    }
}
