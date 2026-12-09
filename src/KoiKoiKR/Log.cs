using System;
using System.IO;
using UnityEngine;

namespace KoiKoiKR
{
    /// <summary>게임 폴더의 KoiKoiKR/KoiKoiKR.log에 남기는 간단한 로그. 실패해도 게임에 영향 없음.</summary>
    internal static class Log
    {
        private static readonly object Gate = new object();
        private static string _path;

        internal static string DataDir
        {
            get { return Path.Combine(Application.dataPath, "KoiKoiKR"); }
        }

        internal static void Init()
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                _path = Path.Combine(DataDir, "KoiKoiKR.log");
                File.WriteAllText(_path, "");
            }
            catch { _path = null; }
        }

        internal static void Info(string msg) { Write("INFO", msg); }
        internal static void Error(string msg, Exception e) { Write("ERROR", msg + " :: " + e); }

        private static void Write(string level, string msg)
        {
            var line = DateTime.Now.ToString("HH:mm:ss.fff") + " [" + level + "] " + msg;
            try { Debug.Log("[KoiKoiKR] " + msg); } catch { }
            if (_path == null) return;
            lock (Gate)
            {
                try { File.AppendAllText(_path, line + Environment.NewLine); } catch { }
            }
        }
    }
}
