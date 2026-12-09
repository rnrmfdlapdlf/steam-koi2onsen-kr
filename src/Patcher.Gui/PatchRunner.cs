using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace KoiKoiKR.Patcher.Gui
{
    /// <summary>
    /// 설치·제거 작업 순서. 사용자에게 보여 줄 단계는 Log로, 세부 내용(삽입 위치·복사 파일)은 내부에만 모아 두었다가
    /// 실패했을 때 patch_error.txt에 함께 남긴다 (계획서 5.6).
    /// </summary>
    internal sealed class PatchRunner
    {
        // 판 하나를 처리할 때 사용자 로그가 대략 몇 줄 나오는지 (진행 막대를 나누는 데만 씀).
        private const int StepsPerTarget = 5;

        private readonly StringBuilder details = new StringBuilder();
        private int done;
        private int total;
        private int stepInTarget;

        public event Action<string> Log;
        public event Action<int> Progress;

        public string ErrorFilePath { get; private set; }

        public static string AppDir
        {
            get { return AppDomain.CurrentDomain.BaseDirectory; }
        }

        /// <summary>배포 폴더의 Assets (= 명령줄 패처의 payload).</summary>
        public static string PayloadDir
        {
            get { return Path.Combine(AppDir, "Assets"); }
        }

        /// <summary>설치 파일이 모두 있는지. 없으면 사용자에게 보여 줄 문장, 있으면 null.</summary>
        public static string CheckPayload()
        {
            if (!File.Exists(Path.Combine(PayloadDir, HookSpec.HooksAssembly + ".dll")))
                return "설치 파일(Assets\\KoiKoiKR.dll)이 없습니다. 압축을 모두 푼 뒤 다시 실행해 주세요.";
            foreach (var name in new[] { "ko_scenario.json", "ko_names.json", "ko_tables.json" })
            {
                if (!File.Exists(Path.Combine(PayloadDir, "data", name)))
                    return "번역 파일(Assets\\data\\" + name + ")이 없습니다. 압축을 모두 푼 뒤 다시 실행해 주세요.";
            }
            return null;
        }

        /// <summary>대상마다 설치한다. 하나가 실패해도 나머지는 계속한다. 모두 성공하면 true.</summary>
        public bool Install(IList<GameTarget> targets, InstallOptions options)
        {
            Begin(targets.Count);
            var failed = new List<string>();
            foreach (var t in targets)
            {
                var label = GameExtras.EditionLabel(t.Edition);
                Detail("== 설치: " + t);
                try
                {
                    GameInstall.Install(t, PayloadDir, Step, Detail, options);
                }
                catch (Exception e)
                {
                    failed.Add(label);
                    Detail(e.ToString());
                    Say("[" + label + "] 실패: " + e.Message);
                    Say("[" + label + "] 원본 게임 파일은 그대로 남아 있습니다.");
                }
                EndTarget();
            }

            var noDlc = targets.Where(t => GameExtras.CheckAdultDlc(t) != AdultDlcState.Installed)
                               .Select(t => GameExtras.EditionLabel(t.Edition)).ToList();
            if (failed.Count < targets.Count && noDlc.Count > 0)
            {
                Say("성인 DLC가 없는 판: " + string.Join(", ", noDlc));
                Say("  받는 곳: " + GameExtras.AdultDlcDownloadUrl + " (한글패치 전후 아무 때나 설치해도 됩니다)");
            }
            return Finish(failed, "설치");
        }

        public bool Uninstall(IList<GameTarget> targets, bool keepConfig)
        {
            Begin(targets.Count);
            var failed = new List<string>();
            foreach (var t in targets)
            {
                var label = GameExtras.EditionLabel(t.Edition);
                Detail("== 제거: " + t);
                try
                {
                    GameInstall.Uninstall(t, keepConfig, Step, Detail);
                }
                catch (Exception e)
                {
                    failed.Add(label);
                    Detail(e.ToString());
                    Say("[" + label + "] 실패: " + e.Message);
                }
                EndTarget();
            }
            return Finish(failed, "제거");
        }

        private void Begin(int count)
        {
            details.Clear();
            details.AppendLine("사랑이 오는 온천 이야기 한글패치 " + MainForm.BuildVersion());
            details.AppendLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            ErrorFilePath = null;
            total = Math.Max(1, count);
            done = 0;
            stepInTarget = 0;
            ReportProgress();
        }

        private bool Finish(List<string> failed, string verb)
        {
            if (failed.Count == 0)
            {
                Say(verb + "를 마쳤습니다.");
                return true;
            }

            ErrorFilePath = WriteErrorFile();
            Say(verb + "하지 못한 판: " + string.Join(", ", failed));
            if (ErrorFilePath != null) Say("자세한 내용: " + ErrorFilePath);
            return false;
        }

        private string WriteErrorFile()
        {
            foreach (var dir in new[] { AppDir, Path.GetTempPath() })
            {
                try
                {
                    var path = Path.Combine(dir, "patch_error.txt");
                    File.WriteAllText(path, details.ToString(), new UTF8Encoding(false));
                    return path;
                }
                catch (Exception) { }
            }
            return null;
        }

        // 사용자 로그 한 줄 = 진행 막대 한 칸.
        private void Step(string line)
        {
            Say(line);
            if (stepInTarget < StepsPerTarget - 1) stepInTarget++;
            ReportProgress();
        }

        private void EndTarget()
        {
            done++;
            stepInTarget = 0;
            ReportProgress();
        }

        private void Say(string line)
        {
            details.AppendLine(line);
            var h = Log;
            if (h != null) h(line);
        }

        private void Detail(string line)
        {
            details.AppendLine("  " + line);
        }

        private void ReportProgress()
        {
            var h = Progress;
            if (h != null) h((done * StepsPerTarget + stepInTarget) * 100 / (total * StepsPerTarget));
        }
    }
}
