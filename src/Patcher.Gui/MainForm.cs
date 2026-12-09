using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace KoiKoiKR.Patcher.Gui
{
    internal sealed class MainForm : Form
    {
        internal const string AppTitle = "사랑이 오는 온천 이야기 한글패치";
        private const string HomePageUrl = "https://rnrmfdlapdlf.github.io/";

        private sealed class TargetRow
        {
            public GameEdition Edition;
            public CheckBox Check;
            public Label State;
            public GameTarget Target;
            public TargetStatus Status;
        }

        private Panel dropPanel;
        private Label pathLabel;
        private Label foundLabel;
        private Label conflictLabel;
        private Label dlcLabel;
        private LinkLabel dlcLink;
        private readonly List<TargetRow> rows = new List<TargetRow>();
        private CheckBox censorCheckBox;
        private ThemedButton installButton;
        private ThemedButton uninstallButton;
        private ThemedProgressBar progressBar;
        private TextBox logTextBox;
        private readonly ToolTip toolTip = new ToolTip();

        private string gameRoot;
        private List<string> conflicts = new List<string>();
        private BackgroundWorker worker;

        public MainForm()
        {
            Text = AppTitle;
            Font = new Font("Malgun Gothic", 9F, FontStyle.Regular, GraphicsUnit.Point);
            BackColor = UiTheme.PageBackground;
            ForeColor = UiTheme.Text;
            MinimumSize = new Size(1000, 660);
            Size = new Size(1100, 680);
            StartPosition = FormStartPosition.CenterScreen;
            AllowDrop = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }

            TableLayoutPanel root = new TableLayoutPanel();
            root.ColumnCount = 3;
            root.RowCount = 3;
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(18, 16, 18, 14);
            root.BackColor = BackColor;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 110F));

            dropPanel = BuildGamePanel();
            root.Controls.Add(dropPanel, 0, 0);
            root.Controls.Add(BuildOptionsPanel(), 1, 0);
            root.Controls.Add(BuildButtonPanel(), 2, 0);

            progressBar = new ThemedProgressBar();
            progressBar.Dock = DockStyle.Fill;
            progressBar.Margin = new Padding(0, 0, 0, 4);
            root.Controls.Add(progressBar, 0, 1);
            root.SetColumnSpan(progressBar, 3);

            CardPanel logCard = new CardPanel();
            logCard.Dock = DockStyle.Fill;
            logCard.Margin = new Padding(0);
            logCard.Padding = new Padding(14, 10, 10, 16);
            logTextBox = new TextBox();
            logTextBox.Dock = DockStyle.Fill;
            logTextBox.BorderStyle = BorderStyle.None;
            logTextBox.BackColor = UiTheme.CardBackground;
            logTextBox.ForeColor = UiTheme.Text;
            logTextBox.ReadOnly = true;
            logTextBox.Multiline = true;
            logTextBox.ScrollBars = ScrollBars.Vertical;
            logTextBox.WordWrap = false;
            logCard.Controls.Add(logTextBox);
            root.Controls.Add(logCard, 0, 2);
            root.SetColumnSpan(logCard, 3);

            Controls.Add(BuildTopBar());
            Controls.Add(root);
            root.BringToFront();

            DragEnter += OnDragEnter;
            DragDrop += OnDragDrop;
            Shown += delegate { FindGameAtStartup(); };
            RefreshState();
        }

        // ───────────────────────── 화면 만들기 ─────────────────────────

        private Panel BuildTopBar()
        {
            Panel bar = new Panel();
            bar.Dock = DockStyle.Top;
            bar.Height = 60;
            bar.BackColor = UiTheme.TopBarBackground;
            bar.Padding = new Padding(22, 0, 18, 3);
            bar.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (SolidBrush line = new SolidBrush(UiTheme.TopBarLine))
                {
                    e.Graphics.FillRectangle(line, 0, bar.Height - 3, bar.Width, 3);
                }
            };

            BrandTitle brandTitle = new BrandTitle(AppTitle, BuildVersion());
            brandTitle.Dock = DockStyle.Left;
            brandTitle.Width = 600;
            brandTitle.BackColor = bar.BackColor;
            bar.Controls.Add(brandTitle);

            ThemedButton homePageButton = new ThemedButton("배포 사이트", 11F);
            homePageButton.Secondary = true;
            homePageButton.Size = new Size(140, 42);
            homePageButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            homePageButton.Click += delegate { OpenUrl(HomePageUrl); };
            bar.Controls.Add(homePageButton);
            bar.Resize += delegate
            {
                homePageButton.Location = new Point(
                    bar.ClientSize.Width - bar.Padding.Right - homePageButton.Width,
                    (bar.ClientSize.Height - bar.Padding.Bottom - homePageButton.Height) / 2);
            };
            return bar;
        }

        private Panel BuildGamePanel()
        {
            CardPanel panel = new CardPanel();
            panel.Dock = DockStyle.Fill;
            panel.Margin = new Padding(0, 0, 14, 14);

            TableLayoutPanel inner = new TableLayoutPanel();
            inner.ColumnCount = 2;
            inner.RowCount = 8;
            inner.Dock = DockStyle.Fill;
            inner.BackColor = UiTheme.CardBackground;
            inner.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            inner.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 12F));
            inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 120F));
            inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 14F));
            inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            inner.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            panel.Controls.Add(inner);
            panel.Controls.Add(new PillLabel("게임 폴더"));

            DropZone dropZone = new DropZone(
                "게임 폴더를 여기에 끌어 놓기",
                "Steam에 설치된 게임은 자동으로 찾습니다 (눌러서 직접 선택)");
            dropZone.Dock = DockStyle.Fill;
            dropZone.Margin = new Padding(0);
            dropZone.Click += OnChooseFolder;
            inner.Controls.Add(dropZone, 0, 1);
            inner.SetColumnSpan(dropZone, 2);

            pathLabel = CreateStatusLabel(true);
            inner.Controls.Add(pathLabel, 0, 3);
            inner.SetColumnSpan(pathLabel, 2);
            foundLabel = CreateStatusLabel(true);
            inner.Controls.Add(foundLabel, 0, 4);
            inner.SetColumnSpan(foundLabel, 2);

            dlcLabel = CreateStatusLabel(true);
            inner.Controls.Add(dlcLabel, 0, 5);
            dlcLink = new LinkLabel();
            dlcLink.Text = "성인 DLC 받기";
            dlcLink.AutoSize = true;
            dlcLink.Anchor = AnchorStyles.Right;
            dlcLink.Margin = new Padding(6, 0, 2, 0);
            dlcLink.Font = new Font(Font.FontFamily, 9.5F, FontStyle.Bold, GraphicsUnit.Point);
            dlcLink.LinkColor = UiTheme.Brand;
            dlcLink.ActiveLinkColor = UiTheme.ButtonShadow;
            dlcLink.BackColor = UiTheme.CardBackground;
            dlcLink.LinkClicked += delegate { OpenUrl(GameExtras.AdultDlcDownloadUrl); };
            toolTip.SetToolTip(dlcLink, GameExtras.AdultDlcDownloadUrl);
            inner.Controls.Add(dlcLink, 1, 5);

            conflictLabel = CreateStatusLabel(true);
            inner.Controls.Add(conflictLabel, 0, 6);
            inner.SetColumnSpan(conflictLabel, 2);

            AttachDropHandlers(panel);
            return panel;
        }

        private Label CreateStatusLabel(bool bold)
        {
            Label label = new Label();
            label.Dock = DockStyle.Fill;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.AutoEllipsis = true;
            label.UseMnemonic = false;
            label.Font = new Font(Font.FontFamily, 9.5F, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Point);
            label.BackColor = UiTheme.CardBackground;
            label.Margin = new Padding(0);
            return label;
        }

        private void AttachDropHandlers(Control control)
        {
            control.AllowDrop = true;
            control.DragEnter += OnDragEnter;
            control.DragDrop += OnDragDrop;
            foreach (Control child in control.Controls)
            {
                AttachDropHandlers(child);
            }
        }

        private Panel BuildOptionsPanel()
        {
            CardPanel panel = new CardPanel();
            panel.Dock = DockStyle.Fill;
            panel.Margin = new Padding(0, 0, 14, 14);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.ColumnCount = 2;
            layout.RowCount = 8;
            layout.Dock = DockStyle.Fill;
            layout.BackColor = UiTheme.CardBackground;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            const float sectionHeight = 28F;
            const float optionHeight = 28F;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 4F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, sectionHeight));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, optionHeight));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, optionHeight));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, sectionHeight + SectionLabel.DividerSpace));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, optionHeight));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            panel.Controls.Add(layout);
            panel.Controls.Add(new PillLabel("패치 옵션"));

            SectionLabel targetSection = CreateSectionLabel("설치 대상", false);
            layout.Controls.Add(targetSection, 0, 1);
            layout.SetColumnSpan(targetSection, 2);
            AddTargetRow(layout, 2, GameEdition.VR);
            AddTargetRow(layout, 3, GameEdition.NonVR);

            SectionLabel settingSection = CreateSectionLabel("설정", true);
            layout.Controls.Add(settingSection, 0, 4);
            layout.SetColumnSpan(settingSection, 2);

            censorCheckBox = CreateOptionCheckBox("가림 마크 제거");
            censorCheckBox.Checked = true;
            layout.Controls.Add(censorCheckBox, 0, 5);
            layout.SetColumnSpan(censorCheckBox, 2);

            Label hint = new Label();
            hint.Dock = DockStyle.Fill;
            hint.UseMnemonic = false;
            hint.ForeColor = UiTheme.SubText;
            hint.BackColor = UiTheme.CardBackground;
            hint.Margin = new Padding(22, 0, 0, 0);
            hint.Text = "그 밖의 설정은 게임 실행 파일 옆의\n'한글패치 설정' 바로가기로 열 수 있습니다.";
            layout.Controls.Add(hint, 0, 6);
            layout.SetColumnSpan(hint, 2);
            return panel;
        }

        private void AddTargetRow(TableLayoutPanel layout, int row, GameEdition edition)
        {
            TargetRow r = new TargetRow();
            r.Edition = edition;
            r.Check = CreateOptionCheckBox(GameExtras.EditionLabel(edition));
            r.Check.CheckedChanged += delegate { UpdateButtons(); };
            r.State = new Label();
            r.State.Dock = DockStyle.Fill;
            r.State.TextAlign = ContentAlignment.MiddleLeft;
            r.State.AutoEllipsis = true;
            r.State.UseMnemonic = false;
            r.State.BackColor = UiTheme.CardBackground;
            r.State.Margin = new Padding(0);
            r.State.Font = new Font(Font.FontFamily, 9F, FontStyle.Bold, GraphicsUnit.Point);
            layout.Controls.Add(r.Check, 0, row);
            layout.Controls.Add(r.State, 1, row);
            rows.Add(r);
        }

        private SectionLabel CreateSectionLabel(string text, bool drawDivider)
        {
            SectionLabel label = new SectionLabel(text, drawDivider);
            label.Dock = DockStyle.Fill;
            label.Margin = new Padding(0);
            return label;
        }

        private CheckBox CreateOptionCheckBox(string text)
        {
            CheckBox checkBox = new CheckBox();
            checkBox.Anchor = AnchorStyles.Left;
            checkBox.AutoSize = true;
            checkBox.Text = text;
            checkBox.ForeColor = UiTheme.Text;
            checkBox.BackColor = UiTheme.CardBackground;
            checkBox.Margin = new Padding(4, 0, 0, 0);
            return checkBox;
        }

        private Panel BuildButtonPanel()
        {
            Panel panel = new Panel();
            panel.BackColor = BackColor;
            panel.Dock = DockStyle.Fill;
            panel.Margin = new Padding(0, 0, 0, 14);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.ColumnCount = 1;
            layout.RowCount = 5;
            layout.Dock = DockStyle.Fill;
            layout.BackColor = BackColor;
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 68F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 18F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 56F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            panel.Controls.Add(layout);

            installButton = new ThemedButton("한글패치 설치", 14F);
            installButton.Anchor = AnchorStyles.None;
            installButton.Size = new Size(190, 64);
            installButton.Click += OnInstallClick;
            layout.Controls.Add(installButton, 0, 1);

            uninstallButton = new ThemedButton("한글패치 제거", 11.5F);
            uninstallButton.Secondary = true;
            uninstallButton.Anchor = AnchorStyles.None;
            uninstallButton.Size = new Size(160, 50);
            uninstallButton.Click += OnUninstallClick;
            layout.Controls.Add(uninstallButton, 0, 3);
            return panel;
        }

        // ───────────────────────── 게임 폴더 ─────────────────────────

        private void FindGameAtStartup()
        {
            string problem = PatchRunner.CheckPayload();
            if (problem != null)
            {
                SetLog(problem);
                return;
            }

            string found = SteamLocator.FindGameRoot();
            if (found != null)
            {
                SelectGame(found);
                return;
            }
            SetLog("Steam 라이브러리에서 게임을 찾지 못했습니다.",
                   "게임 폴더(KoiKoiMonogatariVR)를 위 칸에 끌어 놓거나, 칸을 눌러 게임 실행 파일을 선택해 주세요.");
        }

        private void OnChooseFolder(object sender, EventArgs e)
        {
            if (IsBusy) return;
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "게임 실행 파일 선택 (KoiKoiMonogatariVR.exe)";
                dialog.Filter = "게임 실행 파일 (KoiKoiMonogatari*.exe)|KoiKoiMonogatari*.exe|모든 파일 (*.*)|*.*";
                if (gameRoot != null) dialog.InitialDirectory = gameRoot;
                if (dialog.ShowDialog(this) == DialogResult.OK) SelectGame(dialog.FileName);
            }
        }

        private void OnDragEnter(object sender, DragEventArgs e)
        {
            e.Effect = !IsBusy && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Link : DragDropEffects.None;
        }

        private void OnDragDrop(object sender, DragEventArgs e)
        {
            if (IsBusy) return;
            string[] paths = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (paths != null && paths.Length > 0) SelectGame(paths[0]);
        }

        private void SelectGame(string input)
        {
            string root = SteamLocator.NormalizeGameRoot(input);
            if (root == null)
            {
                AppendLog("게임 폴더가 아닙니다: " + input);
                return;
            }

            gameRoot = root;
            progressBar.Value = 0;
            RefreshState();
            SetLog("게임 폴더: " + root);
            foreach (TargetRow r in rows.Where(x => x.Target != null))
            {
                AppendLog(GameExtras.EditionLabel(r.Edition) + ": " + StateText(r.Status));
            }
            if (conflicts.Count > 0)
            {
                AppendLog("주의: 다른 번역·모드 프로그램의 흔적이 있습니다. 함께 쓰면 문제가 생길 수 있습니다.");
                foreach (string c in conflicts) AppendLog("  " + c);
            }
        }

        // 게임 폴더·대상 상태·성인 DLC를 다시 읽어 화면에 반영한다.
        private void RefreshState()
        {
            List<GameTarget> targets = gameRoot != null ? GameInstall.FindTargets(gameRoot) : new List<GameTarget>();
            conflicts = gameRoot != null ? GameInstall.FindConflicts(gameRoot) : new List<string>();

            foreach (TargetRow r in rows)
            {
                bool hadTarget = r.Target != null;
                r.Target = targets.FirstOrDefault(t => t.Edition == r.Edition);
                r.Status = r.Target != null ? GameInstall.GetStatus(r.Target) : null;
                bool usable = r.Status != null && (r.Status.State == TargetState.Original || r.Status.State == TargetState.Patched);
                r.Check.Enabled = usable && !IsBusy;
                if (!usable) r.Check.Checked = false;
                else if (!hadTarget) r.Check.Checked = true;
                r.State.Text = r.Target == null ? "없음" : StateText(r.Status);
                r.State.ForeColor = StateColor(r.Status);
                if (r.Status != null && r.Status.Note != null) toolTip.SetToolTip(r.State, r.Status.Note);
            }

            if (gameRoot == null)
            {
                pathLabel.Text = "❌ 게임 폴더를 찾지 못했습니다";
                pathLabel.ForeColor = UiTheme.Missing;
                toolTip.SetToolTip(pathLabel, null);
                foundLabel.Text = "○ VR판 / Non-VR판";
                foundLabel.ForeColor = UiTheme.SubText;
            }
            else
            {
                pathLabel.Text = "✅ " + gameRoot;
                pathLabel.ForeColor = UiTheme.Ready;
                toolTip.SetToolTip(pathLabel, gameRoot);
                foundLabel.Text = "✅ 찾은 판: " + string.Join(", ", targets.Select(t => GameExtras.EditionLabel(t.Edition)));
                foundLabel.ForeColor = UiTheme.Ready;
            }

            // 성인 DLC (없어도 설치는 됨, 계획서 5.7)
            List<string> missing = new List<string>();
            List<string> partial = new List<string>();
            foreach (GameTarget t in targets)
            {
                AdultDlcState s = GameExtras.CheckAdultDlc(t);
                if (s == AdultDlcState.Missing) missing.Add(GameExtras.EditionLabel(t.Edition));
                else if (s == AdultDlcState.Partial) partial.Add(GameExtras.EditionLabel(t.Edition));
            }
            if (targets.Count == 0)
            {
                dlcLabel.Text = "○ 성인 DLC";
                dlcLabel.ForeColor = UiTheme.SubText;
                dlcLink.Visible = false;
            }
            else if (missing.Count == 0 && partial.Count == 0)
            {
                dlcLabel.Text = "✅ 성인 DLC 설치됨";
                dlcLabel.ForeColor = UiTheme.Ready;
                dlcLink.Visible = false;
            }
            else
            {
                List<string> parts = new List<string>();
                if (missing.Count > 0) parts.Add("없음: " + string.Join(", ", missing));
                if (partial.Count > 0) parts.Add("일부만 있음: " + string.Join(", ", partial));
                dlcLabel.Text = "⚠ 성인 DLC " + string.Join(" / ", parts);
                dlcLabel.ForeColor = UiTheme.Warning;
                dlcLink.Visible = true;
            }
            toolTip.SetToolTip(dlcLabel, dlcLink.Visible
                ? "성인 DLC가 없어도 한글패치는 설치됩니다.\n성인 장면을 보려면 공식 사이트에서 받아 설치하세요 (패치 전후 아무 때나)."
                : null);

            if (conflicts.Count > 0)
            {
                conflictLabel.Text = "⚠ 다른 번역·모드 흔적 " + conflicts.Count + "개 (로그 참고)";
                conflictLabel.ForeColor = UiTheme.Warning;
                toolTip.SetToolTip(conflictLabel, string.Join("\n", conflicts));
            }
            else
            {
                conflictLabel.Text = "";
                toolTip.SetToolTip(conflictLabel, null);
            }

            UpdateButtons();
        }

        private static string StateText(TargetStatus s)
        {
            if (s == null) return "없음";
            switch (s.State)
            {
                case TargetState.Original: return "원본";
                case TargetState.Patched:
                    return s.PatchApi >= HookSpec.ApiVersion ? "한글패치됨" : "구버전 한글패치 (다시 설치하면 갱신)";
                case TargetState.Unknown: return "알 수 없는 버전 (패치 불가)";
                default: return "없음";
            }
        }

        private static Color StateColor(TargetStatus s)
        {
            if (s == null) return UiTheme.SubText;
            switch (s.State)
            {
                case TargetState.Original: return UiTheme.Heading;
                case TargetState.Patched: return s.PatchApi >= HookSpec.ApiVersion ? UiTheme.Ready : UiTheme.Warning;
                case TargetState.Unknown: return UiTheme.Missing;
                default: return UiTheme.SubText;
            }
        }

        private static bool HasPatchFiles(TargetRow r)
        {
            if (r.Target == null) return false;
            return (r.Status != null && r.Status.State == TargetState.Patched)
                || File.Exists(r.Target.RuntimeDllPath)
                || File.Exists(r.Target.BackupPath)
                || Directory.Exists(r.Target.ModDataDir)
                || File.Exists(GameExtras.ShortcutPath(r.Target));
        }

        private void UpdateButtons()
        {
            bool busy = IsBusy;
            List<TargetRow> chosen = rows.Where(r => r.Check.Checked && r.Target != null).ToList();
            installButton.Enabled = !busy && chosen.Count > 0 && PatchRunner.CheckPayload() == null;
            uninstallButton.Enabled = !busy && chosen.Any(HasPatchFiles);
        }

        // ───────────────────────── 설치·제거 ─────────────────────────

        private bool IsBusy
        {
            get { return worker != null && worker.IsBusy; }
        }

        private List<GameTarget> ChosenTargets()
        {
            return rows.Where(r => r.Check.Checked && r.Target != null).Select(r => r.Target).ToList();
        }

        private bool ConfirmGameClosed(List<GameTarget> targets)
        {
            List<string> running = targets.Where(GameExtras.IsGameRunning).Select(t => GameExtras.EditionLabel(t.Edition)).ToList();
            if (running.Count == 0) return true;
            MessageBox.Show(this, "게임이 실행 중입니다 (" + string.Join(", ", running) + ").\n게임을 종료한 뒤 다시 눌러 주세요.",
                AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        private void OnInstallClick(object sender, EventArgs e)
        {
            List<GameTarget> targets = ChosenTargets();
            if (targets.Count == 0) return;
            string problem = PatchRunner.CheckPayload();
            if (problem != null)
            {
                SetLog(problem);
                return;
            }
            if (!ConfirmGameClosed(targets)) return;
            if (conflicts.Count > 0)
            {
                DialogResult answer = MessageBox.Show(this,
                    "다른 번역·모드 프로그램의 흔적이 있습니다.\n\n" + string.Join("\n", conflicts.Take(8)) +
                    "\n\n함께 쓰면 글자가 깨지거나 게임이 멈출 수 있습니다. 그래도 설치할까요?",
                    AppTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
                if (answer != DialogResult.Yes) return;
            }

            InstallOptions options = new InstallOptions();
            options.RemoveCensorMark = censorCheckBox.Checked;
            SetLog("한글패치 설치를 시작합니다.");
            RunWork(runner => runner.Install(targets, options));
        }

        private void OnUninstallClick(object sender, EventArgs e)
        {
            List<GameTarget> targets = rows.Where(r => r.Check.Checked && HasPatchFiles(r)).Select(r => r.Target).ToList();
            if (targets.Count == 0) return;
            if (!ConfirmGameClosed(targets)) return;

            DialogResult answer = MessageBox.Show(this,
                "한글패치를 제거하고 원본 게임으로 되돌립니다 (" + string.Join(", ", targets.Select(t => GameExtras.EditionLabel(t.Edition))) + ").\n\n" +
                "설정 파일(KoiKoiKR.ini)을 남겨 둘까요?\n" +
                "  예: 설정 파일은 남김 (다시 설치하면 그대로 사용)\n" +
                "  아니요: 설정 파일도 삭제",
                AppTitle, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (answer == DialogResult.Cancel) return;
            bool keepConfig = answer == DialogResult.Yes;
            SetLog("한글패치 제거를 시작합니다.");
            RunWork(runner => runner.Uninstall(targets, keepConfig));
        }

        private void RunWork(Func<PatchRunner, bool> work)
        {
            progressBar.Value = 0;
            worker = new BackgroundWorker();
            worker.WorkerReportsProgress = true;
            SetControlsEnabled(false);
            worker.DoWork += delegate(object s, DoWorkEventArgs args)
            {
                BackgroundWorker w = (BackgroundWorker)s;
                PatchRunner runner = new PatchRunner();
                runner.Log += line => w.ReportProgress(-1, line);
                runner.Progress += percent => w.ReportProgress(percent, null);
                args.Result = work(runner);
            };
            worker.ProgressChanged += delegate(object s, ProgressChangedEventArgs args)
            {
                if (args.ProgressPercentage >= 0) progressBar.Value = args.ProgressPercentage;
                string line = args.UserState as string;
                if (line != null) AppendLog(line);
            };
            worker.RunWorkerCompleted += delegate(object s, RunWorkerCompletedEventArgs args)
            {
                if (args.Error != null)
                {
                    AppendLog("오류: " + args.Error.Message);
                }
                else if (args.Result is bool && (bool)args.Result)
                {
                    progressBar.Value = 100;
                }
                SetControlsEnabled(true);
                RefreshState();
            };
            worker.RunWorkerAsync();
        }

        private void SetControlsEnabled(bool enabled)
        {
            dropPanel.Enabled = enabled;
            censorCheckBox.Enabled = enabled;
            foreach (TargetRow r in rows) r.Check.Enabled = enabled && r.Target != null && r.Status != null
                && (r.Status.State == TargetState.Original || r.Status.State == TargetState.Patched);
            if (!enabled)
            {
                installButton.Enabled = false;
                uninstallButton.Enabled = false;
            }
            else
            {
                UpdateButtons();
            }
        }

        // ───────────────────────── 기타 ─────────────────────────

        // 빌드할 때 넣은 버전(예: v261208)을 읽는다.
        internal static string BuildVersion()
        {
            AssemblyInformationalVersionAttribute attribute = (AssemblyInformationalVersionAttribute)Attribute.GetCustomAttribute(
                typeof(MainForm).Assembly, typeof(AssemblyInformationalVersionAttribute));
            return attribute == null ? String.Empty : attribute.InformationalVersion;
        }

        private void OpenUrl(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                AppendLog("웹 페이지를 열 수 없습니다: " + url + " (" + ex.Message + ")");
            }
        }

        private void SetLog(params string[] lines)
        {
            logTextBox.Text = string.Join(Environment.NewLine, lines);
            ScrollLogToEnd();
        }

        private void AppendLog(string message)
        {
            if (String.IsNullOrEmpty(message)) return;
            if (logTextBox.TextLength > 0) logTextBox.AppendText(Environment.NewLine);
            logTextBox.AppendText(message);
            ScrollLogToEnd();
        }

        private void ScrollLogToEnd()
        {
            logTextBox.SelectionStart = logTextBox.TextLength;
            logTextBox.SelectionLength = 0;
            logTextBox.ScrollToCaret();
        }
    }
}
