using System;
using System.IO;
using System.Linq;
using KoiKoiKR.Patcher;

namespace KoiKoiKR.Patcher.Cli
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            if (args.Length == 0) { Usage(); return 1; }
            try
            {
                var opts = args.Skip(1).ToList();
                string Opt(string name) { var i = opts.IndexOf(name); return i >= 0 && i + 1 < opts.Count ? opts[i + 1] : null; }
                bool Flag(string name) => opts.Contains(name);
                var valued = new[] { "--payload", "--only" };
                var positional = opts.Where((a, i) => !a.StartsWith("--") && (i == 0 || !valued.Contains(opts[i - 1]))).ToList();
                string Pos(int n) => positional.ElementAtOrDefault(n);

                switch (args[0])
                {
                    case "hash": { var h = GameTargets.Sha256(Pos(0)); Console.WriteLine($"{h}  {GameTargets.Identify(h)}"); return 0; }
                    case "roundtrip": return RoundTrip(Pos(0), Pos(1));
                    case "status": return Status(Pos(0));
                    case "install": return Install(Pos(0), Opt("--payload") ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "payload"), Opt("--only"));
                    case "uninstall": return Uninstall(Pos(0), Flag("--keep-config"), Opt("--only"));
                    default: Usage(); return 1;
                }
            }
            catch (Exception e)
            {
                Console.Error.WriteLine("ERROR: " + e.Message);
                return 2;
            }
        }

        private static void Usage()
        {
            Console.WriteLine("kkr-patch status    <게임폴더>");
            Console.WriteLine("kkr-patch install   <게임폴더> [--payload <폴더>] [--only VR|NonVR]");
            Console.WriteLine("kkr-patch uninstall <게임폴더> [--keep-config] [--only VR|NonVR]");
            Console.WriteLine("kkr-patch hash      <Assembly-CSharp.dll>");
            Console.WriteLine("kkr-patch roundtrip <in.dll> <out.dll>");
        }

        private static System.Collections.Generic.List<GameTarget> Targets(string root, string only)
        {
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) throw new DirectoryNotFoundException("게임 폴더가 없습니다: " + root);
            var list = GameInstall.FindTargets(root);
            if (only != null) list = list.Where(t => t.Edition.ToString().Equals(only, StringComparison.OrdinalIgnoreCase)).ToList();
            if (list.Count == 0) throw new InvalidOperationException("패치 대상(Assembly-CSharp.dll)을 찾지 못했습니다.");
            return list;
        }

        private static int Status(string root)
        {
            foreach (var t in Targets(root, null))
            {
                var s = GameInstall.GetStatus(t);
                Console.WriteLine($"{t.Edition,-6} {s.State,-8} backup={(s.BackupOk ? "ok" : "-")} api={s.PatchApi} runtime={(File.Exists(t.RuntimeDllPath) ? "yes" : "no")} {s.Note}");
            }
            foreach (var c in GameInstall.FindConflicts(root)) Console.WriteLine("경고: 다른 모드 흔적 " + c);
            return 0;
        }

        private static int Install(string root, string payload, string only)
        {
            foreach (var c in GameInstall.FindConflicts(root)) Console.WriteLine("경고: 다른 모드 흔적 " + c);
            foreach (var t in Targets(root, only))
            {
                Console.WriteLine("== 설치: " + t);
                GameInstall.Install(t, payload, Console.WriteLine, Console.WriteLine);
            }
            return 0;
        }

        private static int Uninstall(string root, bool keepConfig, string only)
        {
            foreach (var t in Targets(root, only))
            {
                Console.WriteLine("== 제거: " + t);
                GameInstall.Uninstall(t, keepConfig, Console.WriteLine, Console.WriteLine);
            }
            return 0;
        }

        private static int RoundTrip(string input, string output)
        {
            using (var asm = AssemblyIO.Read(input)) AssemblyIO.Write(asm, output);
            Console.WriteLine($"{GameTargets.Sha256(input)} -> {GameTargets.Sha256(output)}");
            return 0;
        }
    }
}
