using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace KoiKoiKR.Patcher
{
    public enum TargetState { Original, Patched, Unknown, Missing }

    /// <summary>게임 폴더 안의 패치 대상 하나 (VR 또는 NonVR).</summary>
    public sealed class GameTarget
    {
        public GameEdition Edition;
        public string DataDir;      // ..._Data
        public string ManagedDir;   // ..._Data/Managed
        public string AssemblyPath; // Managed/Assembly-CSharp.dll
        public string BackupPath => AssemblyPath + ".kkr.bak";
        public string TempPath => AssemblyPath + ".kkr.tmp";
        public string RuntimeDllPath => Path.Combine(ManagedDir, HookSpec.HooksAssembly + ".dll");
        public string ModDataDir => Path.Combine(DataDir, "KoiKoiKR");
        public string ConfigPath => Path.Combine(ModDataDir, GameInstall.ConfigFileName);
        /// <summary>실행 파일이 있는 폴더 (_Data의 부모).</summary>
        public string GameDir => Path.GetDirectoryName(DataDir);

        public override string ToString() { return Edition + " (" + DataDir + ")"; }
    }

    public sealed class TargetStatus
    {
        public GameTarget Target;
        public TargetState State;
        public string Hash;
        public int PatchApi;
        public bool BackupOk;
        public string Note;
    }

    /// <summary>설치·제거·상태 확인. 모든 경로는 사용자가 준 게임 폴더 기준으로만 계산한다.</summary>
    public static class GameInstall
    {
        public const string ConfigFileName = ConfigDefaults.FileName;

        /// <summary>게임 루트(또는 NonVR 폴더)에서 패치 대상들을 찾는다.</summary>
        public static List<GameTarget> FindTargets(string root)
        {
            var list = new List<GameTarget>();
            var candidates = new[] { root, Path.Combine(root, "NonVR") };
            foreach (var dir in candidates.Where(Directory.Exists))
            {
                foreach (var data in Directory.GetDirectories(dir, "*_Data"))
                {
                    var managed = Path.Combine(data, "Managed");
                    var asm = Path.Combine(managed, "Assembly-CSharp.dll");
                    if (!File.Exists(asm)) continue;
                    var name = Path.GetFileName(data);
                    var ed = name.Equals("KoiKoiMonogatariVR_Data", StringComparison.OrdinalIgnoreCase) ? GameEdition.VR
                           : name.Equals("KoiKoiMonogatari_Data", StringComparison.OrdinalIgnoreCase) ? GameEdition.NonVR
                           : GameEdition.Unknown;
                    if (ed == GameEdition.Unknown) continue;
                    list.Add(new GameTarget { Edition = ed, DataDir = data, ManagedDir = managed, AssemblyPath = asm });
                }
            }
            return list;
        }

        public static TargetStatus GetStatus(GameTarget t)
        {
            var s = new TargetStatus { Target = t };
            if (!File.Exists(t.AssemblyPath)) { s.State = TargetState.Missing; return s; }
            s.Hash = GameTargets.Sha256(t.AssemblyPath);
            s.BackupOk = File.Exists(t.BackupPath) && GameTargets.Identify(GameTargets.Sha256(t.BackupPath)) == t.Edition;
            if (GameTargets.Identify(s.Hash) == t.Edition) { s.State = TargetState.Original; return s; }
            try
            {
                using (var asm = AssemblyIO.Read(t.AssemblyPath))
                {
                    if (Injector.IsPatched(asm.MainModule, out var api)) { s.State = TargetState.Patched; s.PatchApi = api; return s; }
                }
            }
            catch (Exception e) { s.Note = "읽기 실패: " + e.Message; }
            s.State = TargetState.Unknown;
            if (s.Note == null) s.Note = "알 수 없는 Assembly-CSharp.dll (다른 판본이거나 다른 모드가 수정함)";
            return s;
        }

        /// <summary>
        /// payloadDir 구성: KoiKoiKR.dll + data/ (data 안의 파일은 _Data/KoiKoiKR/ 로 복사).
        /// log: 사용자에게 보여 줄 단계. detail: 메서드 이름·복사 파일 같은 세부 내용 (한글패치 프로그램은 화면에 표시하지 않음).
        /// </summary>
        public static void Install(GameTarget t, string payloadDir, Action<string> log, Action<string> detail = null, InstallOptions options = null)
        {
            options = options ?? new InstallOptions();
            var label = GameExtras.EditionLabel(t.Edition);
            var runtimeDll = Path.Combine(payloadDir, HookSpec.HooksAssembly + ".dll");
            if (!File.Exists(runtimeDll)) throw new FileNotFoundException("설치 파일(KoiKoiKR.dll)이 없습니다.", runtimeDll);
            if (GameExtras.IsGameRunning(t)) throw new InvalidOperationException("게임이 실행 중입니다. 게임을 종료한 뒤 다시 시도해 주세요.");

            var st = GetStatus(t);
            string source;
            switch (st.State)
            {
                case TargetState.Original:
                    File.Copy(t.AssemblyPath, t.BackupPath, true);
                    if (GameTargets.Identify(GameTargets.Sha256(t.BackupPath)) != t.Edition) throw new IOException("백업 검증 실패");
                    log?.Invoke("[" + label + "] 원본 백업");
                    detail?.Invoke("원본 백업: " + Path.GetFileName(t.BackupPath));
                    source = t.BackupPath;
                    break;
                case TargetState.Patched:
                    if (!st.BackupOk) throw new InvalidOperationException("이미 패치돼 있는데 원본 백업이 없습니다. Steam에서 '파일 무결성 검사' 후 다시 설치하세요.");
                    log?.Invoke("[" + label + "] 이미 패치됨 → 원본 백업에서 다시 패치");
                    source = t.BackupPath;
                    break;
                default:
                    throw new InvalidOperationException(st.Note ?? "패치할 수 없는 상태: " + st.State);
            }

            // 1) 임시 파일에 패치본 작성
            if (File.Exists(t.TempPath)) File.Delete(t.TempPath);
            using (var asm = AssemblyIO.Read(source))
            using (var hooks = Mono.Cecil.AssemblyDefinition.ReadAssembly(new MemoryStream(File.ReadAllBytes(runtimeDll))))
            {
                Injector.Inject(asm.MainModule, hooks.MainModule, detail);
                AssemblyIO.Write(asm, t.TempPath);
            }
            log?.Invoke("[" + label + "] 한글패치 적용");

            // 2) 다시 읽어서 검증
            using (var check = AssemblyIO.Read(t.TempPath))
            {
                var problems = Injector.Verify(check.MainModule);
                if (problems.Count > 0)
                {
                    File.Delete(t.TempPath);
                    throw new InvalidOperationException("패치 검증 실패: " + string.Join("; ", problems));
                }
            }

            // 3) 런타임 DLL·데이터 복사 → 마지막에 게임 DLL 교체
            File.Copy(runtimeDll, t.RuntimeDllPath, true);
            detail?.Invoke("복사: Managed/" + Path.GetFileName(t.RuntimeDllPath));
            var dataSrc = Path.Combine(payloadDir, "data");
            if (Directory.Exists(dataSrc))
            {
                Directory.CreateDirectory(t.ModDataDir);
                foreach (var f in Directory.GetFiles(dataSrc, "*", SearchOption.AllDirectories))
                {
                    var rel = f.Substring(dataSrc.Length).TrimStart('\\', '/');
                    var dst = Path.Combine(t.ModDataDir, rel);
                    if (Path.GetFileName(dst).Equals(ConfigFileName, StringComparison.OrdinalIgnoreCase) && File.Exists(dst)) continue; // 사용자 설정 유지
                    Directory.CreateDirectory(Path.GetDirectoryName(dst));
                    File.Copy(f, dst, true);
                }
                detail?.Invoke("복사: " + Path.GetFileName(t.DataDir) + "/KoiKoiKR/");
            }
            File.Copy(t.TempPath, t.AssemblyPath, true);
            File.Delete(t.TempPath);
            log?.Invoke("[" + label + "] 확인 완료");

            // 4) 설정 파일·바로가기 (실패해도 패치 자체는 끝난 상태)
            if (GameExtras.EnsureConfig(t)) detail?.Invoke("설정 파일 생성: " + ConfigFileName);
            if (options.RemoveCensorMark.HasValue)
            {
                GameExtras.SetConfigValue(t.ConfigPath, "CensorMark", options.RemoveCensorMark.Value ? "false" : "true");
                log?.Invoke("[" + label + "] 가림 마크 " + (options.RemoveCensorMark.Value ? "제거" : "표시"));
            }
            if (options.CreateSettingsShortcut)
            {
                try
                {
                    GameExtras.CreateSettingsShortcut(t);
                    log?.Invoke("[" + label + "] 바로가기 생성: " + GameExtras.SettingsShortcutName.Replace(".lnk", ""));
                }
                catch (Exception e) { log?.Invoke("[" + label + "] 바로가기를 만들지 못했습니다: " + e.Message); }
            }
            detail?.Invoke("완료: " + t.Edition);
        }

        public static void Uninstall(GameTarget t, bool keepConfig, Action<string> log, Action<string> detail = null)
        {
            var label = "[" + GameExtras.EditionLabel(t.Edition) + "] ";
            if (GameExtras.IsGameRunning(t)) throw new InvalidOperationException("게임이 실행 중입니다. 게임을 종료한 뒤 다시 시도해 주세요.");
            var st = GetStatus(t);
            if (st.State == TargetState.Patched)
            {
                if (!st.BackupOk) throw new InvalidOperationException("원본 백업이 없습니다. Steam에서 '파일 무결성 검사'로 복구하세요.");
                File.Copy(t.BackupPath, t.AssemblyPath, true);
                if (GameTargets.Identify(GameTargets.Sha256(t.AssemblyPath)) != t.Edition) throw new IOException("복원 검증 실패");
                log?.Invoke(label + "원본 복원");
            }
            else if (st.State == TargetState.Unknown)
            {
                throw new InvalidOperationException(st.Note);
            }

            DeleteIfExists(t.BackupPath, detail);
            DeleteIfExists(t.TempPath, detail);
            DeleteIfExists(t.RuntimeDllPath, detail);
            if (GameExtras.DeleteSettingsShortcut(t)) log?.Invoke(label + "바로가기 삭제: " + GameExtras.SettingsShortcutName.Replace(".lnk", ""));
            if (Directory.Exists(t.ModDataDir))
            {
                foreach (var f in Directory.GetFiles(t.ModDataDir, "*", SearchOption.AllDirectories))
                {
                    if (keepConfig && Path.GetFileName(f).Equals(ConfigFileName, StringComparison.OrdinalIgnoreCase)) continue;
                    File.Delete(f);
                }
                if (!Directory.EnumerateFileSystemEntries(t.ModDataDir, "*", SearchOption.AllDirectories).Any(e => File.Exists(e)))
                    Directory.Delete(t.ModDataDir, true);
                log?.Invoke(label + "한글 데이터 삭제" + (keepConfig ? " (설정 파일은 남김)" : ""));
            }
            log?.Invoke(label + "제거 완료");
        }

        /// <summary>XUnity/ReiPatcher/BepInEx 흔적 (충돌 경고용).</summary>
        public static List<string> FindConflicts(string root)
        {
            var hits = new List<string>();
            foreach (var dir in new[] { root, Path.Combine(root, "NonVR") }.Where(Directory.Exists))
            {
                foreach (var name in new[] { "BepInEx", "ReiPatcher", "AutoTranslator", "winhttp.dll", "doorstop_config.ini" })
                {
                    var p = Path.Combine(dir, name);
                    if (File.Exists(p) || Directory.Exists(p)) hits.Add(p);
                }
                foreach (var data in Directory.GetDirectories(dir, "*_Data"))
                {
                    var managed = Path.Combine(data, "Managed");
                    if (!Directory.Exists(managed)) continue;
                    hits.AddRange(Directory.GetFiles(managed, "XUnity*.dll"));
                    hits.AddRange(Directory.GetFiles(managed, "ReiPatcher*.dll"));
                }
            }
            return hits;
        }

        private static void DeleteIfExists(string path, Action<string> log)
        {
            if (!File.Exists(path)) return;
            File.Delete(path);
            log?.Invoke("삭제: " + Path.GetFileName(path));
        }
    }
}
