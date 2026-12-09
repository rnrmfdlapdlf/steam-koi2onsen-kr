using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows.Forms;

namespace KoiKoiKR.Patcher.Gui
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            // Mono.Cecil은 exe 안의 리소스에서 읽는다. Cecil을 쓰는 코드가 JIT되기 전에 먼저 등록해야 한다.
            AppDomain.CurrentDomain.AssemblyResolve += ResolveEmbedded;
            return Run(args);
        }

        private static readonly Dictionary<string, Assembly> Loaded = new Dictionary<string, Assembly>(StringComparer.OrdinalIgnoreCase);

        private static Assembly ResolveEmbedded(object sender, ResolveEventArgs e)
        {
            string name = new AssemblyName(e.Name).Name;
            lock (Loaded)
            {
                Assembly asm;
                if (Loaded.TryGetValue(name, out asm)) return asm;
                using (Stream s = typeof(Program).Assembly.GetManifestResourceStream("Embedded." + name + ".dll"))
                {
                    if (s == null) return null;
                    byte[] bytes = new byte[s.Length];
                    int read = 0;
                    while (read < bytes.Length) read += s.Read(bytes, read, bytes.Length - read);
                    asm = Assembly.Load(bytes);
                }
                Loaded[name] = asm;
                return asm;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static int Run(string[] args)
        {
            if (args.Length > 0) return RunCommandLine(args);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
            return 0;
        }

        // 명령줄 모드 (시험·자동화용). 창 프로그램이라 출력을 보려면 리디렉션해야 한다:
        //   KoiKoiKoreanPatcher.exe --status [게임폴더] > out.txt
        //   KoiKoiKoreanPatcher.exe --install [게임폴더] [--only VR|NonVR] [--show-censor]
        //   KoiKoiKoreanPatcher.exe --uninstall [게임폴더] [--only VR|NonVR] [--delete-config]
        // 게임 폴더를 빼면 Steam 라이브러리에서 찾는다.
        private static int RunCommandLine(string[] args)
        {
            Console.SetOut(new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true });
            Console.SetError(new StreamWriter(Console.OpenStandardError(), new UTF8Encoding(false)) { AutoFlush = true });
            try
            {
                List<string> opts = args.Skip(1).ToList();
                string only = Option(opts, "--only");
                string rootArg = opts.Where((a, i) => !a.StartsWith("--") && (i == 0 || opts[i - 1] != "--only")).FirstOrDefault();
                string root = rootArg != null ? SteamLocator.NormalizeGameRoot(rootArg) : SteamLocator.FindGameRoot();
                if (root == null) throw new DirectoryNotFoundException("게임 폴더를 찾지 못했습니다" + (rootArg != null ? ": " + rootArg : "."));

                List<GameTarget> targets = GameInstall.FindTargets(root);
                if (only != null) targets = targets.Where(t => t.Edition.ToString().Equals(only, StringComparison.OrdinalIgnoreCase)).ToList();
                if (targets.Count == 0) throw new InvalidOperationException("패치할 판을 찾지 못했습니다.");

                switch (args[0])
                {
                    case "--status":
                        Console.WriteLine("게임 폴더: " + root);
                        foreach (GameTarget t in targets)
                        {
                            TargetStatus s = GameInstall.GetStatus(t);
                            Console.WriteLine("{0}: {1} (api {2}), 성인 DLC {3}, 설정 바로가기 {4}",
                                GameExtras.EditionLabel(t.Edition), s.State, s.PatchApi, GameExtras.CheckAdultDlc(t),
                                File.Exists(GameExtras.ShortcutPath(t)) ? "있음" : "없음");
                        }
                        foreach (string c in GameInstall.FindConflicts(root)) Console.WriteLine("경고: 다른 모드 흔적 " + c);
                        return 0;

                    case "--install":
                    {
                        string problem = PatchRunner.CheckPayload();
                        if (problem != null) throw new FileNotFoundException(problem);
                        PatchRunner runner = new PatchRunner();
                        runner.Log += Console.WriteLine;
                        InstallOptions options = new InstallOptions();
                        options.RemoveCensorMark = !opts.Contains("--show-censor");
                        return runner.Install(targets, options) ? 0 : 1;
                    }

                    case "--uninstall":
                    {
                        PatchRunner runner = new PatchRunner();
                        runner.Log += Console.WriteLine;
                        return runner.Uninstall(targets, !opts.Contains("--delete-config")) ? 0 : 1;
                    }

                    default:
                        Console.Error.WriteLine("사용법: KoiKoiKoreanPatcher.exe --status|--install|--uninstall [게임폴더] [--only VR|NonVR] [--show-censor] [--delete-config]");
                        return 2;
                }
            }
            catch (Exception e)
            {
                Console.Error.WriteLine("오류: " + e.Message);
                return 1;
            }
        }

        private static string Option(List<string> opts, string name)
        {
            int i = opts.IndexOf(name);
            return i >= 0 && i + 1 < opts.Count ? opts[i + 1] : null;
        }
    }
}
