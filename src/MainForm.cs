using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace LxMusicSourceManager
{
    public sealed class MainForm : Form
    {
        private readonly string _dataDir;
        private readonly Color _pageBack = Color.FromArgb(246, 247, 249);
        private readonly Color _mutedText = Color.FromArgb(90, 96, 105);

        private TabControl _tabs;
        private ListView _onlineList;
        private ListView _installedList;
        private Label _lblFeedInfo;
        private Label _lblInstalledInfo;
        private ToolStripStatusLabel _statusLabel;
        private ToolStripStatusLabel _pathLabel;
        private Button _btnRefreshOnline;
        private Button _btnSelectAll;
        private Button _btnSelectNone;
        private Button _btnImport;
        private Button _btnOneClickImport;
        private Button _btnRefreshInstalled;
        private Button _btnSetActive;
        private Button _btnCheckUpdates;
        private Button _btnOneClickUpdate;
        private Button _btnOpenFolder;
        private Button _btnLaunch;
        private CheckBox _chkUseAfterImport;
        private CheckBox _chkMirror;
        private List<OnlineSource> _onlineSources = new List<OnlineSource>();
        private bool _busy;
        private int _downloadDone;

        public MainForm(string dataDir)
        {
            _dataDir = dataDir;
            Text = "LX Music 音源管理器";
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(1000, 690);
            MinimumSize = new Size(900, 590);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = _pageBack;
            try { Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point); }
            catch { Font = SystemFonts.MessageBoxFont; }
            LoadApplicationIcon();

            BuildUi();
            if (Environment.GetEnvironmentVariable("LX_GUI_TEST_NO_AUTOLOAD") != "1")
                Shown += OnFormShown;
        }

        private void LoadApplicationIcon()
        {
            try
            {
                using (Stream stream = typeof(MainForm).Assembly.GetManifestResourceStream("LxSourceDesk.app.ico"))
                {
                    if (stream != null)
                    {
                        Icon = new System.Drawing.Icon(stream);
                        return;
                    }
                }
            }
            catch { }
            try { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        }

        private Button MakeButton(string text, int width)
        {
            Button button = new Button();
            button.Text = text;
            button.Width = width;
            button.Height = 32;
            button.Margin = new Padding(0, 5, 8, 0);
            button.UseVisualStyleBackColor = true;
            return button;
        }

        private FlowLayoutPanel MakeTopBar()
        {
            FlowLayoutPanel bar = new FlowLayoutPanel();
            bar.Dock = DockStyle.Fill;
            bar.FlowDirection = FlowDirection.LeftToRight;
            bar.WrapContents = false;
            bar.BackColor = _pageBack;
            bar.Padding = new Padding(0, 4, 0, 0);
            return bar;
        }

        private TableLayoutPanel MakeTabLayout(bool bottomTall)
        {
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.BackColor = _pageBack;
            layout.ColumnCount = 1;
            layout.RowCount = 3;
            layout.Padding = new Padding(10, 8, 10, 6);
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, bottomTall ? 52F : 46F));
            return layout;
        }

        private void BuildUi()
        {
            _tabs = new TabControl();
            _tabs.Dock = DockStyle.Fill;
            _tabs.Padding = new Point(16, 7);
            _tabs.TabPages.Add(BuildOnlineTab());
            _tabs.TabPages.Add(BuildInstalledTab());

            StatusStrip strip = new StatusStrip();
            strip.Dock = DockStyle.Fill;
            strip.SizingGrip = false;
            strip.BackColor = Color.FromArgb(238, 240, 243);
            _statusLabel = new ToolStripStatusLabel("就绪");
            _statusLabel.Spring = true;
            _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            _pathLabel = new ToolStripStatusLabel(_dataDir);
            _pathLabel.ForeColor = _mutedText;
            strip.Items.Add(_statusLabel);
            strip.Items.Add(_pathLabel);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 2;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 25F));
            root.Controls.Add(_tabs, 0, 0);
            root.Controls.Add(strip, 0, 1);
            Controls.Add(root);
        }

        private TabPage BuildOnlineTab()
        {
            TabPage page = new TabPage("在线音源");
            page.BackColor = _pageBack;
            page.Padding = new Padding(4);
            TableLayoutPanel layout = MakeTabLayout(true);

            FlowLayoutPanel top = MakeTopBar();
            _lblFeedInfo = new Label();
            _lblFeedInfo.AutoSize = true;
            _lblFeedInfo.Text = "正在读取在线音源列表…";
            _lblFeedInfo.ForeColor = _mutedText;
            _lblFeedInfo.Margin = new Padding(2, 11, 14, 0);
            _btnRefreshOnline = MakeButton("刷新列表", 96);
            _btnRefreshOnline.Click += OnRefreshOnlineClick;
            _btnSelectAll = MakeButton("全选", 72);
            _btnSelectAll.Click += OnSelectAllClick;
            _btnSelectNone = MakeButton("清空选择", 88);
            _btnSelectNone.Click += OnSelectNoneClick;
            top.Controls.Add(_lblFeedInfo);
            top.Controls.Add(_btnRefreshOnline);
            top.Controls.Add(_btnSelectAll);
            top.Controls.Add(_btnSelectNone);

            _onlineList = new ListView();
            _onlineList.Dock = DockStyle.Fill;
            _onlineList.View = View.Details;
            _onlineList.CheckBoxes = true;
            _onlineList.FullRowSelect = true;
            _onlineList.HideSelection = false;
            _onlineList.GridLines = true;
            _onlineList.MultiSelect = false;
            _onlineList.BorderStyle = BorderStyle.FixedSingle;
            _onlineList.BackColor = Color.White;
            _onlineList.Columns.Add("编号", 58);
            _onlineList.Columns.Add("在线音源", 360);
            _onlineList.Columns.Add("版本", 180);
            _onlineList.Columns.Add("处理状态", 290);
            _onlineList.Resize += OnOnlineListResize;

            FlowLayoutPanel bottom = MakeTopBar();
            bottom.Padding = new Padding(0, 5, 0, 0);
            _chkUseAfterImport = new CheckBox();
            _chkUseAfterImport.AutoSize = true;
            _chkUseAfterImport.Text = "导入/更新后，把最后一个变更的音源设为当前音源";
            _chkUseAfterImport.Margin = new Padding(2, 9, 18, 0);
            _chkMirror = new CheckBox();
            _chkMirror.AutoSize = true;
            _chkMirror.Text = "优先用加速链接";
            _chkMirror.Margin = new Padding(2, 9, 18, 0);
            _btnImport = MakeButton("导入选中", 132);
            _btnImport.Height = 34;
            _btnImport.Click += OnImportClick;
            _btnOneClickImport = MakeButton("一键导入全部", 145);
            _btnOneClickImport.Height = 34;
            _btnOneClickImport.Click += OnOneClickImportClick;
            bottom.Controls.Add(_chkUseAfterImport);
            bottom.Controls.Add(_chkMirror);
            bottom.Controls.Add(_btnImport);
            bottom.Controls.Add(_btnOneClickImport);

            layout.Controls.Add(top, 0, 0);
            layout.Controls.Add(_onlineList, 0, 1);
            layout.Controls.Add(bottom, 0, 2);
            page.Controls.Add(layout);
            return page;
        }

        private TabPage BuildInstalledTab()
        {
            TabPage page = new TabPage("已安装音源");
            page.BackColor = _pageBack;
            page.Padding = new Padding(4);
            TableLayoutPanel layout = MakeTabLayout(false);

            FlowLayoutPanel top = MakeTopBar();
            _lblInstalledInfo = new Label();
            _lblInstalledInfo.AutoSize = true;
            _lblInstalledInfo.Text = "正在读取已安装音源…";
            _lblInstalledInfo.ForeColor = _mutedText;
            _lblInstalledInfo.Margin = new Padding(2, 11, 14, 0);
            _btnRefreshInstalled = MakeButton("刷新已安装", 110);
            _btnRefreshInstalled.Click += OnRefreshInstalledClick;
            top.Controls.Add(_lblInstalledInfo);
            top.Controls.Add(_btnRefreshInstalled);

            _installedList = new ListView();
            _installedList.Dock = DockStyle.Fill;
            _installedList.View = View.Details;
            _installedList.FullRowSelect = true;
            _installedList.HideSelection = false;
            _installedList.GridLines = true;
            _installedList.MultiSelect = false;
            _installedList.BorderStyle = BorderStyle.FixedSingle;
            _installedList.BackColor = Color.White;
            _installedList.Columns.Add("序号", 55);
            _installedList.Columns.Add("已安装音源（脚本内名称）", 340);
            _installedList.Columns.Add("版本", 180);
            _installedList.Columns.Add("当前使用", 115);
            _installedList.Columns.Add("自动更新追踪", 125);
            _installedList.SelectedIndexChanged += delegate { UpdateActions(); };
            _installedList.Resize += OnInstalledListResize;

            FlowLayoutPanel bottom = MakeTopBar();
            bottom.Padding = new Padding(0, 5, 0, 0);
            _btnSetActive = MakeButton("设为当前音源", 135);
            _btnSetActive.Click += OnSetActiveClick;
            _btnCheckUpdates = MakeButton("检查并更新已安装", 175);
            _btnCheckUpdates.Click += OnCheckUpdatesClick;
            _btnOneClickUpdate = MakeButton("一键更新", 110);
            _btnOneClickUpdate.Click += OnOneClickUpdateClick;
            _btnLaunch = MakeButton("启动 LX Music", 135);
            _btnLaunch.Click += OnLaunchClick;
            _btnOpenFolder = MakeButton("打开数据目录", 125);
            _btnOpenFolder.Click += OnOpenFolderClick;
            bottom.Controls.Add(_btnSetActive);
            bottom.Controls.Add(_btnCheckUpdates);
            bottom.Controls.Add(_btnOneClickUpdate);
            bottom.Controls.Add(_btnLaunch);
            bottom.Controls.Add(_btnOpenFolder);

            layout.Controls.Add(top, 0, 0);
            layout.Controls.Add(_installedList, 0, 1);
            layout.Controls.Add(bottom, 0, 2);
            page.Controls.Add(layout);
            return page;
        }

        private void OnOnlineListResize(object sender, EventArgs e)
        {
            if (_onlineList.Columns.Count < 4) return;
            int available = _onlineList.ClientSize.Width - 58 - 180 - 290 - 24;
            if (available < 240) available = 240;
            _onlineList.Columns[1].Width = available;
        }

        private void OnInstalledListResize(object sender, EventArgs e)
        {
            if (_installedList.Columns.Count < 5) return;
            int available = _installedList.ClientSize.Width - 55 - 180 - 115 - 125 - 28;
            if (available < 240) available = 240;
            _installedList.Columns[1].Width = available;
        }

        private void SetStatus(string text)
        {
            _statusLabel.Text = text;
        }

        private void ShowError(string title, Exception error)
        {
            string message = error == null ? "未知错误" : error.Message;
            string hint = "";
            if (error is UnauthorizedAccessException || error is IOException)
                hint = "\r\n\r\n写入被拒绝。请从 Windows 文件资源管理器双击启动本程序；仍然失败时，右键程序 →“以管理员身份运行”。";
            MessageBox.Show(this, title + "：\r\n\r\n" + message + hint, "操作失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private void ShowRunningWarning()
        {
            string message = "检测到 LX Music 正在运行。\r\n\r\n请先完全退出 LX Music：\r\n" +
                "• 如果开启了托盘模式：右键托盘图标 → 退出；\r\n" +
                "• 如果没有托盘图标（例如你的当前配置）：直接关闭 LX Music 主窗口。\r\n\r\n" +
                "退出后再操作。本程序不会自动结束 LX Music，也不会打断正在播放的音乐。";
            MessageBox.Show(this, message, "需要先退出 LX Music", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
            _tabs.Enabled = !busy;
            UpdateActions();
        }

        private void UpdateActions()
        {
            bool idle = !_busy;
            _btnRefreshOnline.Enabled = idle;
            _btnSelectAll.Enabled = idle && _onlineList.Items.Count > 0;
            _btnSelectNone.Enabled = idle && _onlineList.Items.Count > 0;
            _btnImport.Enabled = idle && _onlineList.Items.Count > 0;
            _btnOneClickImport.Enabled = idle;
            _btnRefreshInstalled.Enabled = idle;
            _btnSetActive.Enabled = idle && _installedList.SelectedItems.Count > 0;
            _btnCheckUpdates.Enabled = idle && _installedList.Items.Count > 0;
            _btnOneClickUpdate.Enabled = idle;
            _btnOpenFolder.Enabled = idle;
            _btnLaunch.Enabled = idle;
            _chkUseAfterImport.Enabled = idle;
            _chkMirror.Enabled = idle;
            _btnImport.Text = idle ? "导入选中" : "处理中…";
        }

        private async void OnFormShown(object sender, EventArgs e)
        {
            try { RefreshInstalledView(); }
            catch (Exception error) { _lblInstalledInfo.Text = "读取已安装音源失败"; ShowError("读取已安装音源失败", error); }

            SetBusy(true);
            try { await LoadOnlineAsync(); }
            catch (Exception error)
            {
                _lblFeedInfo.Text = "在线列表读取失败，可点击“刷新列表”重试";
                SetStatus("在线列表读取失败");
                ShowError("读取在线音源列表失败", error);
            }
            finally { SetBusy(false); }
        }

        private async Task LoadOnlineAsync()
        {
            _lblFeedInfo.Text = "正在读取在线音源列表…";
            SetStatus("正在读取 " + LxCore.SourcePageUrl);
            FeedResult feed = await LxCore.LoadFeedAsync();
            PopulateOnlineList(feed);
            SetStatus("在线列表已更新。");
        }

        private void PopulateOnlineList(FeedResult feed)
        {
            _onlineSources = feed.Sources;
            _onlineList.BeginUpdate();
            try
            {
                _onlineList.Items.Clear();
                foreach (OnlineSource source in _onlineSources)
                {
                    ListViewItem item = new ListViewItem(new string[]
                    {
                        source.Number.ToString(),
                        source.Name ?? "",
                        source.VersionText ?? "",
                        source.State ?? ""
                    });
                    item.Tag = source;
                    item.Checked = false;
                    _onlineList.Items.Add(item);
                }
            }
            finally { _onlineList.EndUpdate(); }
            string updated = string.IsNullOrEmpty(feed.Updated) ? "" : "｜页面更新于 " + feed.Updated;
            _lblFeedInfo.Text = string.Format("共 {0} 个在线音源{1}｜勾选后点“导入选中”", _onlineSources.Count, updated);
            UpdateActions();
        }

        private void UpdateOnlineStates()
        {
            _onlineList.BeginUpdate();
            try
            {
                foreach (ListViewItem item in _onlineList.Items)
                {
                    OnlineSource source = item.Tag as OnlineSource;
                    if (source != null && item.SubItems.Count >= 4)
                        item.SubItems[3].Text = source.State ?? "";
                }
            }
            finally { _onlineList.EndUpdate(); }
        }

        private async void OnRefreshOnlineClick(object sender, EventArgs e)
        {
            if (_busy) return;
            SetBusy(true);
            try { await LoadOnlineAsync(); }
            catch (Exception error)
            {
                SetStatus("在线列表读取失败");
                _lblFeedInfo.Text = "在线列表读取失败，可点击“刷新列表”重试";
                ShowError("读取在线音源列表失败", error);
            }
            finally { SetBusy(false); }
        }

        private void OnSelectAllClick(object sender, EventArgs e)
        {
            foreach (ListViewItem item in _onlineList.Items) item.Checked = true;
            UpdateActions();
        }

        private void OnSelectNoneClick(object sender, EventArgs e)
        {
            foreach (ListViewItem item in _onlineList.Items) item.Checked = false;
            UpdateActions();
        }

        private void OnRefreshInstalledClick(object sender, EventArgs e)
        {
            try
            {
                RefreshInstalledView();
                SetStatus("已安装音源列表已刷新。");
            }
            catch (Exception error) { ShowError("读取已安装音源失败", error); }
        }

        private void RefreshInstalledView()
        {
            List<InstalledEntry> entries = LxCore.GetInstalled(_dataDir);
            _installedList.BeginUpdate();
            try
            {
                _installedList.Items.Clear();
                int number = 1;
                string activeName = "";
                foreach (InstalledEntry entry in entries)
                {
                    ListViewItem item = new ListViewItem(new string[]
                    {
                        (number++).ToString(),
                        entry.Name ?? "",
                        entry.Version ?? "",
                        entry.IsActive ? "★ 当前使用" : "",
                        entry.IsTracked ? "已追踪" : ""
                    });
                    item.Tag = entry.Id;
                    if (entry.IsActive)
                    {
                        item.BackColor = Color.FromArgb(230, 244, 234);
                        item.ForeColor = Color.FromArgb(0, 92, 54);
                        activeName = entry.Name;
                    }
                    _installedList.Items.Add(item);
                }
                _lblInstalledInfo.Text = "已安装 " + entries.Count + " 个自定义源" +
                    (string.IsNullOrEmpty(activeName) ? "" : "｜当前：" + activeName);
            }
            finally { _installedList.EndUpdate(); }
            UpdateActions();
        }

        private bool ConfirmUpdateConflicts(List<DownloadResult> conflicts)
        {
            string names = string.Join("、", conflicts.Take(10).Select(delegate(DownloadResult d) { return d.Meta.Name; }).ToArray());
            if (conflicts.Count > 10) names += " 等";
            string message = string.Format(
                "发现 {0} 个同名但内容不同的已安装音源：\r\n{1}\r\n\r\n" +
                "选择“是”：用新下载的版本原位更新这些同名音源。\r\n" +
                "选择“否”：保留旧版本，跳过这些同名项，只处理其他源。\r\n\r\n" +
                "是否更新同名音源？", conflicts.Count, names);
            return MessageBox.Show(this, message, "同名音源", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        private async Task PrepareAutomaticWriteAsync(Progress<string> progress)
        {
            if (LxCore.IsLxMusicRunning())
            {
                SetStatus("正在自动关闭正在运行的 LX Music…");
                await LxCore.CloseLxMusicAsync(progress);
            }
            string exe = LxCore.FindLxMusicExe();
            if (string.IsNullOrEmpty(exe))
            {
                SetStatus("未检测到 LX Music，正在自动下载并安装…");
                exe = await LxCore.EnsureLxMusicInstalledAsync(progress);
                if (string.IsNullOrEmpty(exe)) exe = LxCore.FindLxMusicExe();
                if (string.IsNullOrEmpty(exe)) throw new Exception("LX Music 安装完成后仍找不到 lx-music-desktop.exe。");
                SetStatus("LX Music 安装完成，正在首次启动以初始化数据目录…");
                await LxCore.InitializeLxMusicDataAsync(exe, _dataDir, progress);
                if (LxCore.IsLxMusicRunning()) await LxCore.CloseLxMusicAsync(progress);
            }
        }

        private void StartLxMusicProcess(string exe)
        {
            ProcessStartInfo info = new ProcessStartInfo();
            info.FileName = exe;
            info.UseShellExecute = true;
            info.WorkingDirectory = Path.GetDirectoryName(exe);
            Process.Start(info);
        }

        private void RestoreLxMusicAfterAutomaticAction()
        {
            if (LxCore.IsLxMusicRunning()) return;
            string exe = LxCore.FindLxMusicExe();
            if (string.IsNullOrEmpty(exe)) return;
            try
            {
                StartLxMusicProcess(exe);
                SetStatus("已自动重新启动 LX Music。");
            }
            catch (Exception error)
            {
                SetStatus("未能自动重新启动 LX Music。");
                ShowError("重新启动 LX Music 失败", error);
            }
        }

        private async void OnOneClickImportClick(object sender, EventArgs e)
        {
            if (_busy) return;
            bool restoreRunning = LxCore.IsLxMusicRunning();
            SetBusy(true);
            try
            {
                Progress<string> setupProgress = new Progress<string>(delegate(string text) { SetStatus(text); });
                await PrepareAutomaticWriteAsync(setupProgress);

                SetStatus("正在读取在线音源列表…");
                FeedResult feed = await LxCore.LoadFeedAsync();
                PopulateOnlineList(feed);
                List<OnlineSource> picked = new List<OnlineSource>(_onlineSources);
                if (picked.Count == 0)
                {
                    SetStatus("在线列表中没有可导入的音源。");
                    MessageBox.Show(this, "在线列表中没有可导入的音源。", "一键导入", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                foreach (OnlineSource source in picked) source.State = "等待下载";
                UpdateOnlineStates();
                _downloadDone = 0;
                Progress<int> progress = new Progress<int>(delegate(int count)
                {
                    _downloadDone += count;
                    SetStatus(string.Format("正在下载并校验全部在线音源… {0}/{1}", _downloadDone, picked.Count));
                });
                SetStatus(string.Format("正在下载并校验全部 {0} 个在线音源（不会执行其中的脚本）…", picked.Count));
                List<DownloadResult> results = await LxCore.DownloadManyAsync(picked, progress, _chkMirror.Checked);
                int successCount = 0;
                foreach (DownloadResult result in results)
                {
                    if (result.Ok) successCount++;
                    else result.Source.State = "下载失败";
                }
                UpdateOnlineStates();
                if (successCount == 0)
                {
                    SetStatus("全部下载失败，未修改任何文件。");
                    ShowDownloadFailures(results);
                    return;
                }
                if (LxCore.IsLxMusicRunning())
                {
                    restoreRunning = true;
                    await LxCore.CloseLxMusicAsync(setupProgress);
                }
                SetStatus("正在写入 LX Music 配置…");
                ChangeSummary summary = LxCore.ImportDownloaded(_dataDir, results, _chkUseAfterImport.Checked, ConfirmUpdateConflicts);
                foreach (DownloadResult result in results)
                {
                    if (!result.Ok) continue;
                    string state;
                    if (summary.ResultStates.TryGetValue(result, out state)) result.Source.State = state;
                }
                UpdateOnlineStates();
                RefreshInstalledView();
                ShowImportSummary(summary, results);
                SetStatus(string.Format("一键导入完成：新增 {0}，更新 {1}，已存在 {2}，跳过 {3}。",
                    summary.Added.Count, summary.Updated.Count, summary.Unchanged.Count, summary.Skipped.Count));
            }
            catch (Exception error)
            {
                SetStatus("一键导入失败：" + error.Message);
                ShowError("一键导入失败", error);
                try { RefreshInstalledView(); } catch { }
            }
            finally
            {
                SetBusy(false);
                if (restoreRunning) RestoreLxMusicAfterAutomaticAction();
            }
        }

        private async void OnOneClickUpdateClick(object sender, EventArgs e)
        {
            if (_busy) return;
            bool restoreRunning = LxCore.IsLxMusicRunning();
            SetBusy(true);
            try
            {
                Progress<string> setupProgress = new Progress<string>(delegate(string text) { SetStatus(text); });
                await PrepareAutomaticWriteAsync(setupProgress);
                List<InstalledEntry> installed = LxCore.GetInstalled(_dataDir);
                if (installed.Count == 0)
                {
                    SetStatus("LX Music 已安装，但还没有可更新的已安装音源。");
                    MessageBox.Show(this,
                        "LX Music 已安装并可正常启动，但当前还没有已安装的自定义音源。\r\n请先点击“一键导入全部”。",
                        "没有可更新的音源", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                SetStatus("正在读取在线音源列表…");
                FeedResult feed = await LxCore.LoadFeedAsync();
                PopulateOnlineList(feed);
                if (_onlineSources.Count == 0)
                {
                    SetStatus("在线列表中没有可用于检查更新的音源。");
                    MessageBox.Show(this, "在线列表中没有可用于检查更新的音源。", "一键更新", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                _downloadDone = 0;
                Progress<int> progress = new Progress<int>(delegate(int count)
                {
                    _downloadDone += count;
                    SetStatus(string.Format("正在检查已安装音源的更新… {0}/{1}", _downloadDone, _onlineSources.Count));
                });
                SetStatus("正在检查已安装音源的更新…");
                List<DownloadResult> results = await LxCore.DownloadManyAsync(_onlineSources, progress, _chkMirror.Checked);
                int failedCount = 0;
                foreach (DownloadResult result in results)
                {
                    if (result.Ok) continue;
                    failedCount++;
                    result.Source.State = "下载失败";
                }
                UpdateOnlineStates();
                if (LxCore.IsLxMusicRunning())
                {
                    restoreRunning = true;
                    await LxCore.CloseLxMusicAsync(setupProgress);
                }
                SetStatus("正在写入 LX Music 配置…");
                ChangeSummary summary = LxCore.UpdateExisting(_dataDir, results);
                foreach (DownloadResult result in results)
                {
                    if (!result.Ok) continue;
                    string state;
                    if (summary.ResultStates.TryGetValue(result, out state)) result.Source.State = state;
                }
                UpdateOnlineStates();
                RefreshInstalledView();

                StringBuilder sb = new StringBuilder();
                sb.AppendLine("一键更新完成（只更新已安装音源，不新增，不更改当前音源）。");
                sb.AppendLine(string.Format("更新 {0} 个，已是最新 {1} 个，在线列表中未安装 {2} 个，下载失败 {3} 个。",
                    summary.Updated.Count, summary.Unchanged.Count, summary.Unmatched, failedCount));
                AppendNameList(sb, "已更新：", summary.Updated);
                if (summary.Warnings.Count > 0)
                {
                    sb.AppendLine();
                    foreach (string warning in summary.Warnings) sb.AppendLine("提示：" + warning);
                }
                if (summary.Backups.Count > 0)
                {
                    sb.AppendLine();
                    foreach (string backup in summary.Backups) sb.AppendLine("已备份：" + backup);
                }
                MessageBox.Show(this, sb.ToString(), "一键更新结果", MessageBoxButtons.OK, MessageBoxIcon.Information);
                SetStatus(string.Format("一键更新完成：更新 {0}，已是最新 {1}，下载失败 {2}。",
                    summary.Updated.Count, summary.Unchanged.Count, failedCount));
            }
            catch (Exception error)
            {
                SetStatus("一键更新失败：" + error.Message);
                ShowError("一键更新失败", error);
                try { RefreshInstalledView(); } catch { }
            }
            finally
            {
                SetBusy(false);
                if (restoreRunning) RestoreLxMusicAfterAutomaticAction();
            }
        }

        private async void OnImportClick(object sender, EventArgs e)
        {
            if (_busy) return;
            List<OnlineSource> picked = new List<OnlineSource>();
            foreach (ListViewItem item in _onlineList.Items)
            {
                OnlineSource source = item.Tag as OnlineSource;
                if (item.Checked && source != null) picked.Add(source);
            }
            if (picked.Count == 0)
            {
                MessageBox.Show(this, "请先勾选要导入的在线音源。", "没有选择", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (LxCore.IsLxMusicRunning()) { ShowRunningWarning(); return; }

            SetBusy(true);
            try
            {
                foreach (OnlineSource source in picked) source.State = "等待下载";
                UpdateOnlineStates();
                _downloadDone = 0;
                Progress<int> progress = new Progress<int>(delegate(int count)
                {
                    _downloadDone += count;
                    SetStatus(string.Format("正在下载并校验音源… {0}/{1}", _downloadDone, picked.Count));
                });
                SetStatus(string.Format("正在下载并校验 {0} 个音源（不会执行其中的脚本）…", picked.Count));
                List<DownloadResult> results = await LxCore.DownloadManyAsync(picked, progress, _chkMirror.Checked);

                int successCount = 0;
                foreach (DownloadResult result in results)
                {
                    if (result.Ok) successCount++;
                    else result.Source.State = "下载失败";
                }
                UpdateOnlineStates();
                if (successCount == 0)
                {
                    SetStatus("全部下载失败，未修改任何文件。");
                    ShowDownloadFailures(results);
                    return;
                }
                if (LxCore.IsLxMusicRunning())
                {
                    foreach (DownloadResult result in results)
                        if (result.Ok) result.Source.State = "未写入（LX 正在运行）";
                    UpdateOnlineStates();
                    SetStatus("下载期间 LX Music 被启动，本次未写入。");
                    ShowRunningWarning();
                    return;
                }

                SetStatus("正在写入 LX Music 配置…");
                ChangeSummary summary = LxCore.ImportDownloaded(_dataDir, results, _chkUseAfterImport.Checked, ConfirmUpdateConflicts);
                foreach (DownloadResult result in results)
                {
                    if (!result.Ok) continue;
                    string state;
                    if (summary.ResultStates.TryGetValue(result, out state)) result.Source.State = state;
                }
                UpdateOnlineStates();
                RefreshInstalledView();
                ShowImportSummary(summary, results);
                SetStatus(string.Format("导入完成：新增 {0}，更新 {1}，已存在 {2}，跳过 {3}。",
                    summary.Added.Count, summary.Updated.Count, summary.Unchanged.Count, summary.Skipped.Count));
            }
            catch (Exception error)
            {
                SetStatus("导入失败：" + error.Message);
                ShowError("导入失败", error);
                try { RefreshInstalledView(); } catch { }
            }
            finally { SetBusy(false); }
        }

        private void ShowDownloadFailures(List<DownloadResult> results)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("所选音源都没有下载成功，未修改任何文件。");
            sb.AppendLine();
            foreach (DownloadResult result in results)
            {
                if (result.Ok) continue;
                sb.AppendLine("• " + result.Source.Name + "：" + result.Error);
            }
            MessageBox.Show(this, sb.ToString(), "下载失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private void ShowImportSummary(ChangeSummary summary, List<DownloadResult> results)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("处理完成。");
            sb.AppendLine(string.Format("新增 {0} 个，更新 {1} 个，已存在 {2} 个，同名跳过 {3} 个。",
                summary.Added.Count, summary.Updated.Count, summary.Unchanged.Count, summary.Skipped.Count));
            AppendNameList(sb, "新增：", summary.Added);
            AppendNameList(sb, "已更新：", summary.Updated);
            AppendNameList(sb, "同名已跳过：", summary.Skipped);

            List<string> failed = new List<string>();
            foreach (DownloadResult result in results)
                if (!result.Ok) failed.Add(result.Source.Name + "（" + result.Error + "）");
            AppendNameList(sb, "下载失败：", failed);

            if (_chkUseAfterImport.Checked && !string.IsNullOrEmpty(summary.TargetName))
            {
                sb.AppendLine();
                if (summary.ActiveChanged)
                    sb.AppendLine("已将「" + summary.TargetName + "」设为当前音源；重新启动 LX Music 后生效。");
                else if (summary.Warnings.Count == 0)
                    sb.AppendLine("未更改当前音源；本次最后变更的音源可能已经在使用。");
            }
            if (summary.Warnings.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("提示：");
                foreach (string warning in summary.Warnings) sb.AppendLine("• " + warning);
            }
            if (summary.Backups.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("已备份原数据：");
                foreach (string backup in summary.Backups) sb.AppendLine("• " + backup);
            }
            MessageBox.Show(this, sb.ToString(), "导入结果", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static void AppendNameList(StringBuilder sb, string title, List<string> names)
        {
            if (names == null || names.Count == 0) return;
            sb.AppendLine();
            sb.AppendLine(title);
            foreach (string name in names) sb.AppendLine("• " + name);
        }

        private void OnSetActiveClick(object sender, EventArgs e)
        {
            if (_busy) return;
            if (_installedList.SelectedItems.Count == 0)
            {
                MessageBox.Show(this, "请先在列表中选中一个已安装音源。", "没有选择", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (LxCore.IsLxMusicRunning()) { ShowRunningWarning(); return; }
            ListViewItem selected = _installedList.SelectedItems[0];
            string id = selected.Tag as string;
            string name = selected.SubItems[1].Text;
            if (string.IsNullOrEmpty(id)) return;
            try
            {
                ChangeSummary summary = LxCore.SetActive(_dataDir, id);
                RefreshInstalledView();
                if (summary.Warnings.Count > 0)
                    MessageBox.Show(this, string.Join("\r\n", summary.Warnings.ToArray()), "未能设置当前音源", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                else if (summary.ActiveChanged)
                    MessageBox.Show(this, "已将「" + name + "」设为当前音源。\r\n重新启动 LX Music 后生效。", "设置成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                else
                    MessageBox.Show(this, "「" + name + "」已经是当前音源。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                SetStatus("当前音源设置已更新。");
            }
            catch (Exception error) { ShowError("设置当前音源失败", error); }
        }

        private async void OnCheckUpdatesClick(object sender, EventArgs e)
        {
            if (_busy) return;
            if (LxCore.IsLxMusicRunning()) { ShowRunningWarning(); return; }
            SetBusy(true);
            try
            {
                SetStatus("正在读取在线音源列表…");
                FeedResult feed = await LxCore.LoadFeedAsync();
                PopulateOnlineList(feed);
                _downloadDone = 0;
                Progress<int> progress = new Progress<int>(delegate(int count)
                {
                    _downloadDone += count;
                    SetStatus(string.Format("正在检查已安装音源的更新… {0}/{1}", _downloadDone, _onlineSources.Count));
                });
                SetStatus("正在检查已安装音源的更新…");
                List<DownloadResult> results = await LxCore.DownloadManyAsync(_onlineSources, progress, _chkMirror.Checked);
                int failedCount = 0;
                foreach (DownloadResult result in results)
                {
                    if (result.Ok) continue;
                    failedCount++;
                    result.Source.State = "下载失败";
                }
                UpdateOnlineStates();
                if (LxCore.IsLxMusicRunning())
                {
                    foreach (DownloadResult result in results)
                        if (result.Ok) result.Source.State = "未写入（LX 正在运行）";
                    UpdateOnlineStates();
                    SetStatus("检查期间 LX Music 被启动，本次未写入。");
                    ShowRunningWarning();
                    return;
                }

                ChangeSummary summary = LxCore.UpdateExisting(_dataDir, results);
                foreach (DownloadResult result in results)
                {
                    if (!result.Ok) continue;
                    string state;
                    if (summary.ResultStates.TryGetValue(result, out state)) result.Source.State = state;
                }
                UpdateOnlineStates();
                RefreshInstalledView();

                StringBuilder sb = new StringBuilder();
                sb.AppendLine("检查完成（只更新已安装音源，不新增，不改当前音源）。");
                sb.AppendLine(string.Format("更新 {0} 个，已是最新 {1} 个，在线列表中未安装 {2} 个，下载失败 {3} 个。",
                    summary.Updated.Count, summary.Unchanged.Count, summary.Unmatched, failedCount));
                AppendNameList(sb, "已更新：", summary.Updated);
                if (summary.Warnings.Count > 0)
                {
                    sb.AppendLine();
                    foreach (string warning in summary.Warnings) sb.AppendLine("提示：" + warning);
                }
                if (summary.Backups.Count > 0)
                {
                    sb.AppendLine();
                    foreach (string backup in summary.Backups) sb.AppendLine("已备份：" + backup);
                }
                MessageBox.Show(this, sb.ToString(), "检查更新", MessageBoxButtons.OK, MessageBoxIcon.Information);
                SetStatus(string.Format("检查更新完成：更新 {0}，已是最新 {1}，下载失败 {2}。",
                    summary.Updated.Count, summary.Unchanged.Count, failedCount));
            }
            catch (Exception error)
            {
                SetStatus("检查更新失败：" + error.Message);
                ShowError("检查更新失败", error);
            }
            finally { SetBusy(false); }
        }

        private async void OnLaunchClick(object sender, EventArgs e)
        {
            if (_busy) return;
            string exe = LxCore.FindLxMusicExe();
            if (string.IsNullOrEmpty(exe))
            {
                string question = "未检测到 LX Music。\r\n\r\n是否自动下载并安装官方最新版？\r\n" +
                    "程序会从 GitHub 的官方发布页下载约 120 MB 的安装包，静默安装到当前用户目录，完成后自动启动 LX Music。\r\n\r\n" +
                    "选择“是”开始自动安装，选择“否”取消。";
                DialogResult answer = MessageBox.Show(this, question, "自动安装 LX Music", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1);
                if (answer != DialogResult.Yes) return;

                SetBusy(true);
                try
                {
                    Progress<string> progress = new Progress<string>(delegate(string text) { SetStatus(text); });
                    exe = await LxCore.EnsureLxMusicInstalledAsync(progress);
                }
                catch (Exception error)
                {
                    SetStatus("安装 LX Music 失败：" + error.Message);
                    ShowError("安装 LX Music 失败", error);
                    return;
                }
                finally { SetBusy(false); }
            }
            try
            {
                ProcessStartInfo info = new ProcessStartInfo();
                info.FileName = exe;
                info.UseShellExecute = true;
                info.WorkingDirectory = Path.GetDirectoryName(exe);
                Process.Start(info);
                SetStatus("已启动 LX Music。");
            }
            catch (Exception error) { ShowError("启动 LX Music 失败", error); }
        }

        private void OnOpenFolderClick(object sender, EventArgs e)
        {
            try
            {
                if (!Directory.Exists(_dataDir))
                {
                    MessageBox.Show(this, "数据目录不存在：\r\n" + _dataDir, "找不到数据目录", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                ProcessStartInfo info = new ProcessStartInfo();
                info.FileName = "explorer.exe";
                info.Arguments = "\"" + _dataDir + "\"";
                info.UseShellExecute = true;
                Process.Start(info);
            }
            catch (Exception error) { ShowError("打开数据目录失败", error); }
        }
    }
}
