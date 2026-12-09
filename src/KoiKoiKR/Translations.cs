using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace KoiKoiKR
{
    /// <summary>
    /// ko_scenario.json : { "format":1, "lines": { "TextID": "한국어", ... } }
    /// ko_names.json    : { "format":1, "sheets": { "시트명": { "ID": "한국어", ... }, ... } }
    /// ko_tables.json   : { "format":1, "tables": { "InstructionText"|"LoadingText": { "ID": "한국어" } } }
    /// 원문은 들어 있지 않다 (배포 원칙).
    /// </summary>
    internal sealed class Translations
    {
        public readonly Dictionary<string, string> Lines = new Dictionary<string, string>(StringComparer.Ordinal);
        public readonly Dictionary<string, Dictionary<string, string>> Names = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        /// <summary>ID 대소문자 무시 (게임의 LoadingTips가 대소문자 무시로 찾음).</summary>
        public readonly Dictionary<string, Dictionary<string, string>> Tables = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);

        public static Translations Load(string dir)
        {
            var t = new Translations();
            var sp = Path.Combine(dir, "ko_scenario.json");
            if (File.Exists(sp))
            {
                var root = (Dictionary<string, object>)MiniJson.Parse(File.ReadAllText(sp, Encoding.UTF8));
                foreach (var kv in (Dictionary<string, object>)root["lines"])
                    if (kv.Value is string s) t.Lines[kv.Key] = s;
            }
            else Log.Info("ko_scenario.json 없음 → 대사는 원문 그대로");

            if (!LoadNested(Path.Combine(dir, "ko_names.json"), "sheets", t.Names, StringComparer.Ordinal))
                Log.Info("ko_names.json 없음 → 이름·UI는 원문 그대로");
            if (!LoadNested(Path.Combine(dir, "ko_tables.json"), "tables", t.Tables, StringComparer.OrdinalIgnoreCase))
                Log.Info("ko_tables.json 없음 → 조작 안내·로딩 팁은 원문 그대로");
            return t;
        }

        private static bool LoadNested(string path, string key, Dictionary<string, Dictionary<string, string>> into, StringComparer idCmp)
        {
            if (!File.Exists(path)) return false;
            var root = (Dictionary<string, object>)MiniJson.Parse(File.ReadAllText(path, Encoding.UTF8));
            foreach (var group in (Dictionary<string, object>)root[key])
            {
                var map = new Dictionary<string, string>(idCmp);
                foreach (var kv in (Dictionary<string, object>)group.Value)
                    if (kv.Value is string s) map[kv.Key] = s;
                into[group.Key] = map;
            }
            return true;
        }
    }
}
