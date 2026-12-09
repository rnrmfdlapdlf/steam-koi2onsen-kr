using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace KoiKoiKR.Patcher
{
    public enum AdultDlcState { Installed, Partial, Missing }

    /// <summary>설치 옵션. null 항목은 건드리지 않는다.</summary>
    public sealed class InstallOptions
    {
        /// <summary>true = 가림 마크 제거(CensorMark = false), false = 표시(true), null = ini 그대로.</summary>
        public bool? RemoveCensorMark;
        /// <summary>실행 파일 옆에 "한글패치 설정" 바로가기를 만든다.</summary>
        public bool CreateSettingsShortcut = true;
    }

    /// <summary>설치 외 부가 기능: 성인 DLC 확인, 게임 실행 중 확인, ini 한 줄 고치기, 설정 바로가기.</summary>
    public static class GameExtras
    {
        public const string AdultDlcDownloadUrl = "https://koi2onsen.com/download/";
        public const string SettingsShortcutName = "한글패치 설정.lnk";

        // 성인 DLC zip(koikoi(vr)_for_adult_ver8)이 StreamingAssets/aa/StandaloneWindows64에 넣는 번들 이름 앞부분.
        // VR판·NonVR판 모두 같은 이름 규칙이고 뒤의 해시만 다르다.
        private static readonly string[] AdultBundlePrefixes =
        {
            "adult_partsdatabase_assets_all_",
            "hide_assets_all_",
            "poseicon_adult_assets_all_",
            "prfabs_adult_assets_all_",
            "scenes_adult_assets_all_",
            "scenes_adult_scenes_all_",
            "scenes_freeadult_assets_all_",
            "scenes_freeadult_scenes_all_",
            "sounddataasset_adult_assets_all_",
        };

        public static AdultDlcState CheckAdultDlc(GameTarget t)
        {
            var dir = Path.Combine(t.DataDir, "StreamingAssets", "aa", "StandaloneWindows64");
            if (!Directory.Exists(dir)) return AdultDlcState.Missing;
            var names = Directory.GetFiles(dir, "*.bundle").Select(Path.GetFileName).ToList();
            int found = AdultBundlePrefixes.Count(p => names.Any(n => n.StartsWith(p, StringComparison.OrdinalIgnoreCase)));
            return found == AdultBundlePrefixes.Length ? AdultDlcState.Installed
                 : found == 0 ? AdultDlcState.Missing
                 : AdultDlcState.Partial;
        }

        public static string ProcessName(GameTarget t)
        {
            return t.Edition == GameEdition.VR ? "KoiKoiMonogatariVR" : "KoiKoiMonogatari";
        }

        /// <summary>게임이 실행 중이거나 게임 DLL이 잠겨 있으면 true.</summary>
        public static bool IsGameRunning(GameTarget t)
        {
            try
            {
                foreach (var p in Process.GetProcessesByName(ProcessName(t)))
                {
                    p.Dispose();
                    return true;
                }
            }
            catch (Exception) { }
            if (!File.Exists(t.AssemblyPath)) return false;
            try
            {
                using (new FileStream(t.AssemblyPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
                return false;
            }
            catch (IOException) { return true; }
            catch (UnauthorizedAccessException) { return false; } // 읽기 전용 등은 설치 단계에서 따로 오류가 난다
        }

        /// <summary>ini가 없으면 게임 코드와 같은 기본값으로 만든다. 만들었으면 true.</summary>
        public static bool EnsureConfig(GameTarget t)
        {
            if (File.Exists(t.ConfigPath)) return false;
            Directory.CreateDirectory(t.ModDataDir);
            File.WriteAllText(t.ConfigPath, ConfigDefaults.Text, new UTF8Encoding(false));
            return true;
        }

        /// <summary>"키 = 값" 줄 하나만 바꾼다 (주석·다른 줄·사용자 값은 그대로). 키가 없으면 끝에 붙인다.</summary>
        public static void SetConfigValue(string path, string key, string value)
        {
            var text = File.ReadAllText(path, Encoding.UTF8);
            var nl = text.Contains("\r\n") ? "\r\n" : "\n";
            var lines = text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None).ToList();
            bool done = false;
            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i].Trim();
                if (line.Length == 0 || line[0] == ';' || line[0] == '#' || line[0] == '[') continue;
                int eq = line.IndexOf('=');
                if (eq <= 0 || !line.Substring(0, eq).Trim().Equals(key, StringComparison.OrdinalIgnoreCase)) continue;
                lines[i] = key + " = " + value;
                done = true;
            }
            if (!done)
            {
                while (lines.Count > 0 && lines[lines.Count - 1].Length == 0) lines.RemoveAt(lines.Count - 1);
                lines.Add(key + " = " + value);
                lines.Add("");
            }
            File.WriteAllText(path, string.Join(nl, lines), new UTF8Encoding(false));
        }

        public static string ShortcutPath(GameTarget t)
        {
            return Path.Combine(t.GameDir, SettingsShortcutName);
        }

        /// <summary>실행 파일 옆에 ini를 여는 바로가기를 만든다 (Windows 기본 WScript.Shell, 덮어쓰기).</summary>
        public static void CreateSettingsShortcut(GameTarget t)
        {
            var type = Type.GetTypeFromProgID("WScript.Shell");
            if (type == null) throw new InvalidOperationException("바로가기를 만들 수 없습니다 (WScript.Shell 없음).");
            object shell = null, link = null;
            try
            {
                shell = Activator.CreateInstance(type);
                link = type.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { ShortcutPath(t) });
                var lt = link.GetType();
                lt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, new object[] { t.ConfigPath });
                lt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, link, new object[] { t.ModDataDir });
                lt.InvokeMember("Description", BindingFlags.SetProperty, null, link, new object[] { "사랑이 오는 온천 이야기 한글패치 설정 (KoiKoiKR.ini)" });
                lt.InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
            }
            finally
            {
                if (link != null && Marshal.IsComObject(link)) Marshal.FinalReleaseComObject(link);
                if (shell != null && Marshal.IsComObject(shell)) Marshal.FinalReleaseComObject(shell);
            }
        }

        public static bool DeleteSettingsShortcut(GameTarget t)
        {
            var p = ShortcutPath(t);
            if (!File.Exists(p)) return false;
            File.Delete(p);
            return true;
        }

        public static string EditionLabel(GameEdition e)
        {
            return e == GameEdition.VR ? "VR판" : e == GameEdition.NonVR ? "Non-VR판" : e.ToString();
        }
    }
}
