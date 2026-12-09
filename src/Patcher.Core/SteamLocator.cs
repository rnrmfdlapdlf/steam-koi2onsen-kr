using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace KoiKoiKR.Patcher
{
    /// <summary>Steam 라이브러리에서 게임 폴더를 찾고, 사용자가 넣은 경로를 게임 최상위 폴더로 맞춘다.</summary>
    public static class SteamLocator
    {
        public const string GameFolderName = "KoiKoiMonogatariVR";

        /// <summary>Steam 라이브러리를 모두 뒤져 게임 최상위 폴더를 찾는다. 없으면 null.</summary>
        public static string FindGameRoot()
        {
            foreach (var library in FindLibraries())
            {
                var root = Path.Combine(library, "steamapps", "common", GameFolderName);
                if (GameInstall.FindTargets(root).Count > 0) return root;
            }
            return null;
        }

        public static List<string> FindLibraries()
        {
            var result = new List<string>();
            var steam = ReadSteamPath();
            if (steam == null) return result;
            result.Add(steam);
            var vdf = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
            if (File.Exists(vdf))
            {
                // "path"		"D:\\SteamLibrary"
                foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"((?:[^\"\\\\]|\\\\.)*)\""))
                {
                    var path = m.Groups[1].Value.Replace("\\\\", "\\");
                    if (Directory.Exists(path)) result.Add(path);
                }
            }
            return result.Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static string ReadSteamPath()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                {
                    var v = key?.GetValue("SteamPath") as string;
                    if (!string.IsNullOrEmpty(v) && Directory.Exists(v)) return Path.GetFullPath(v.Replace('/', '\\'));
                }
                using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Valve\Steam"))
                {
                    var v = key?.GetValue("InstallPath") as string;
                    if (!string.IsNullOrEmpty(v) && Directory.Exists(v)) return Path.GetFullPath(v);
                }
            }
            catch (Exception) { }
            return null;
        }

        /// <summary>
        /// 사용자가 넣은 파일·폴더(게임 폴더, NonVR 폴더, _Data 폴더, exe 등)를 게임 최상위 폴더로 맞춘다.
        /// 패치 대상을 하나도 찾지 못하면 null.
        /// </summary>
        public static string NormalizeGameRoot(string input)
        {
            if (string.IsNullOrEmpty(input)) return null;
            var dir = File.Exists(input) ? Path.GetDirectoryName(Path.GetFullPath(input)) : Path.GetFullPath(input);
            if (!Directory.Exists(dir)) return null;
            // 위로 올라가면서 VR판 _Data 또는 NonVR 폴더가 있는 곳을 찾는다.
            for (var d = new DirectoryInfo(dir); d != null; d = d.Parent)
            {
                if (Directory.Exists(Path.Combine(d.FullName, "KoiKoiMonogatariVR_Data")) ||
                    Directory.Exists(Path.Combine(d.FullName, "NonVR", "KoiKoiMonogatari_Data")))
                    return d.FullName;
            }
            // NonVR만 따로 복사해 둔 경우
            for (var d = new DirectoryInfo(dir); d != null; d = d.Parent)
                if (GameInstall.FindTargets(d.FullName).Count > 0) return d.FullName;
            return null;
        }
    }
}
