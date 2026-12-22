using System;
using System.Collections.Generic;
using System.ComponentModel;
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

        private TabControl _tabs;
        private ListView _onlineList;
        private ListView _installedList;
        private ContextMenuStrip _installedMenu;
        private ContextMenuStrip _onlineMenu;
        private Label _lblFeedInfo;
        private Label _lblInstalledInfo;
        private StatusStrip _statusStrip;
        private ToolStripStatusLabel _statusLabel;
        private ToolStripProgressBar _statusProgress;
        private ToolStripStatusLabel _pathLabel;
        private Button _btnRefreshOnline;
        private Button _btnOneClickImport;
        private Button _btnOneClickUpdate;
        private Button _btnLaunch;
        private CheckBox _chkMirror;
        private CheckBox _chkSelectAllRows;
        private TableLayoutPanel _root;
        private List<OnlineSource> _onlineSources = new List<OnlineSource>();
        private bool _busy;
        private bool _syncingOnlineSelection;
        private int _downloadDone;

        public MainForm(string dataDir)
        {
            _dataDir = dataDir;
            Text = "LX Music 音源管理器 v" + typeof(MainForm).Assembly.GetName().Version.ToString(3);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(1000, 690);
            MinimumSize = new Size(900, 590);
            StartPosition = FormStartPosition.CenterScreen;
            try { Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point); }
            catch { Font = SystemFonts.MessageBoxFont; }
            LoadApplicationIcon();

            BuildUi();
            ApplyTheme();
            AppTheme.Changed += OnThemeChanged;
            HandleCreated += delegate { NativeTheme.ApplyWindow(this, AppTheme.Current.IsDark); };
            FormClosed += delegate { AppTheme.Changed -= OnThemeChanged; };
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

        private Button MakeButton(string text, int width, bool primary)
        {
            ThemedButton button = new ThemedButton();
            button.Text = text;
            button.Width = width;
            button.Height = 32;
            button.Margin = new Padding(0, 5, 8, 0);
            button.Primary = primary;
            return button;
        }

        private FlowLayoutPanel MakeTopBar()
        {
            FlowLayoutPanel bar = new FlowLayoutPanel();
            bar.Dock = DockStyle.Fill;
            bar.FlowDirection = FlowDirection.LeftToRight;
            bar.WrapContents = false;
            bar.BackColor = AppTheme.Current.Page;
            bar.Padding = new Padding(0, 4, 0, 0);
            return bar;
        }

        private TableLayoutPanel MakeTabLayout(bool hasBottom)
        {
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.BackColor = AppTheme.Current.Page;
            layout.ColumnCount = 1;
            layout.RowCount = hasBottom ? 3 : 2;
            layout.Padding = new Padding(10, 8, 10, 6);
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            if (hasBottom) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));
            return layout;
        }

        private void BuildUi()
        {
            _tabs = new ThemedTabControl();
            _tabs.Dock = DockStyle.Fill;
            _tabs.TabPages.Add(BuildOnlineTab());
            _tabs.TabPages.Add(BuildInstalledTab());

            _statusStrip = new StatusStrip();
            _statusStrip.Dock = DockStyle.Fill;
            _statusStrip.SizingGrip = false;
            _statusStrip.Renderer = new ThemeToolStripRenderer();
            _statusLabel = new ToolStripStatusLabel("就绪");
            _statusLabel.Spring = true;
            _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            _statusProgress = new ToolStripProgressBar();
            _statusProgress.AutoSize = false;
            _statusProgress.Width = 140;
            _statusProgress.Visible = false;
            _pathLabel = new ToolStripStatusLabel(_dataDir);
            _statusStrip.Items.Add(_statusLabel);
            _statusStrip.Items.Add(_statusProgress);
            _statusStrip.Items.Add(_pathLabel);

            _root = new TableLayoutPanel();
            _root.Dock = DockStyle.Fill;
            _root.ColumnCount = 1;
            _root.RowCount = 2;
            _root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            _root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 25F));
            _root.Controls.Add(_tabs, 0, 0);
            _root.Controls.Add(_statusStrip, 0, 1);
            Controls.Add(_root);
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                BeginInvoke(new EventHandler(OnThemeChanged), sender, e);
                return;
            }
            ApplyTheme();
        }

        private void ApplyTheme()
        {
            ThemeColors theme = AppTheme.Current;
            BackColor = theme.Page;
            ForeColor = theme.Ink;
            if (_root != null) _root.BackColor = theme.Page;
            if (_tabs != null)
            {
                _tabs.BackColor = theme.Page;
                foreach (TabPage page in _tabs.TabPages)
                {
                    page.BackColor = theme.Page;
                    page.ForeColor = theme.Ink;
                    ApplyThemeTree(page, theme);
                }
                _tabs.Invalidate();
            }
            if (_lblFeedInfo != null) _lblFeedInfo.ForeColor = theme.Ink2;
            if (_lblInstalledInfo != null) _lblInstalledInfo.ForeColor = theme.Ink2;
            if (_statusStrip != null)
            {
                _statusStrip.BackColor = theme.PageAlt;
                _statusStrip.ForeColor = theme.Ink;
                _statusStrip.Renderer = new ThemeToolStripRenderer();
            }
            if (_statusLabel != null) _statusLabel.ForeColor = theme.Ink;
            if (_pathLabel != null) _pathLabel.ForeColor = theme.Ink3;
            ApplyMenuTheme(_installedMenu, theme);
            ApplyMenuTheme(_onlineMenu, theme);
            ThemedListView online = _onlineList as ThemedListView;
            if (online != null) online.ApplyTheme();
            ThemedListView installed = _installedList as ThemedListView;
            if (installed != null) installed.ApplyTheme();
            NativeTheme.ApplyWindow(this, theme.IsDark);
            Invalidate(true);
        }

        private static void ApplyMenuTheme(ContextMenuStrip menu, ThemeColors theme)
        {
            if (menu == null) return;
            menu.Renderer = new ThemeToolStripRenderer();
            menu.BackColor = theme.Surface;
            menu.ForeColor = theme.Ink;
            foreach (ToolStripItem item in menu.Items) item.ForeColor = theme.Ink;
        }

        private static void ApplyThemeTree(Control parent, ThemeColors theme)
        {
            foreach (Control child in parent.Controls)
            {
                if (child is ThemedListView || child is ThemedButton || child is ThemedCheckBox) { }
                else if (child is FlowLayoutPanel || child is TableLayoutPanel || child is Panel)
                    child.BackColor = theme.Page;
                ThemedButton button = child as ThemedButton;
                if (button != null) button.ApplyTheme();
                ThemedCheckBox check = child as ThemedCheckBox;
                if (check != null) check.ApplyTheme();
                Label label = child as Label;
                if (label != null && label.ForeColor != theme.Ink2) label.ForeColor = theme.Ink;
                if (child.HasChildren) ApplyThemeTree(child, theme);
            }
        }

        private TabPage BuildOnlineTab()
        {
            TabPage page = new TabPage("在线音源");
            page.BackColor = AppTheme.Current.Page;
            page.Padding = new Padding(4);
            TableLayoutPanel layout = MakeTabLayout(true);

            FlowLayoutPanel top = MakeTopBar();
            _lblFeedInfo = new Label();
            _lblFeedInfo.AutoSize = true;
            _lblFeedInfo.Text = "正在读取在线音源列表…";
            _lblFeedInfo.ForeColor = AppTheme.Current.Ink2;
            _lblFeedInfo.Margin = new Padding(2, 11, 14, 0);
            top.Controls.Add(_lblFeedInfo);

            _onlineList = new ThemedListView();
            _onlineList.Dock = DockStyle.Fill;
            _onlineList.View = View.Details;
            _onlineList.CheckBoxes = true;
            _onlineList.FullRowSelect = true;
            _onlineList.HideSelection = false;
            _onlineList.MultiSelect = false;
            _onlineList.Columns.Add("编号", 58);
            _onlineList.Columns.Add("在线音源", 360);
            _onlineList.Columns.Add("版本", 180);
            _onlineList.Columns.Add("处理状态", 290);
            _onlineList.Resize += OnOnlineListResize;
            _onlineList.ItemChecked += OnOnlineItemChecked;
            _onlineMenu = new ContextMenuStrip();
            _onlineMenu.Renderer = new ThemeToolStripRenderer();
            ToolStripMenuItem onlineQrItem = new ToolStripMenuItem("二维码安装");
            onlineQrItem.Click += OnOnlineMenuQrCodeClick;
            _onlineMenu.Items.Add(onlineQrItem);
            _onlineMenu.Opening += OnOnlineMenuOpening;
            _onlineList.ContextMenuStrip = _onlineMenu;
            _onlineList.MouseDown += OnOnlineListMouseDown;

            FlowLayoutPanel bottom = MakeTopBar();
            bottom.Padding = new Padding(0, 5, 0, 0);
            _chkSelectAllRows = new ThemedCheckBox();
            _chkSelectAllRows.AutoSize = true;
            _chkSelectAllRows.Text = "全选";
            _chkSelectAllRows.Margin = new Padding(2, 8, 16, 0);
            _chkSelectAllRows.CheckedChanged += OnSelectAllRowsChanged;
            _chkMirror = new ThemedCheckBox();
            _chkMirror.AutoSize = true;
            _chkMirror.Text = "优先用加速链接";
            _chkMirror.Checked = true;
            _chkMirror.Margin = new Padding(2, 9, 18, 0);
            _btnOneClickImport = MakeButton("一键导入", 125, true);
            _btnOneClickImport.Height = 34;
            _btnOneClickImport.Click += OnOneClickImportClick;
            _btnOneClickUpdate = MakeButton("一键更新", 110, false);
            _btnOneClickUpdate.Height = 34;
            _btnOneClickUpdate.Click += OnOneClickUpdateClick;
            _btnLaunch = MakeButton("播放音乐", 115, true);
            _btnLaunch.Height = 34;
            _btnLaunch.Click += OnLaunchClick;
            _btnRefreshOnline = MakeButton("刷新列表", 96, false);
            _btnRefreshOnline.Height = 34;
            _btnRefreshOnline.Click += OnRefreshOnlineClick;
            bottom.Controls.Add(_chkSelectAllRows);
            bottom.Controls.Add(_chkMirror);
            bottom.Controls.Add(_btnRefreshOnline);
            bottom.Controls.Add(_btnOneClickImport);
            bottom.Controls.Add(_btnOneClickUpdate);
            bottom.Controls.Add(_btnLaunch);

            layout.Controls.Add(top, 0, 0);
            layout.Controls.Add(_onlineList, 0, 1);
            layout.Controls.Add(bottom, 0, 2);
            page.Controls.Add(layout);
            return page;
        }

        private TabPage BuildInstalledTab()
        {
            TabPage page = new TabPage("已安装音源");
            page.BackColor = AppTheme.Current.Page;
            page.Padding = new Padding(4);
            TableLayoutPanel layout = MakeTabLayout(false);

            FlowLayoutPanel top = MakeTopBar();
            _lblInstalledInfo = new Label();
            _lblInstalledInfo.AutoSize = true;
            _lblInstalledInfo.Text = "正在读取已安装音源…";
            _lblInstalledInfo.ForeColor = AppTheme.Current.Ink2;
            _lblInstalledInfo.Margin = new Padding(2, 11, 14, 0);
            top.Controls.Add(_lblInstalledInfo);

            _installedList = new ThemedListView();
            _installedList.Dock = DockStyle.Fill;
            _installedList.View = View.Details;
            _installedList.FullRowSelect = true;
            _installedList.HideSelection = false;
            _installedList.MultiSelect = false;
            _installedList.Columns.Add("序号", 55);
            _installedList.Columns.Add("已安装音源（脚本内名称）", 340);
            _installedList.Columns.Add("版本", 180);
            _installedList.Columns.Add("当前使用", 115);
            _installedList.Columns.Add("自动更新追踪", 125);
            _installedList.SelectedIndexChanged += delegate { UpdateActions(); };
            _installedList.ItemActivate += OnInstalledItemActivate;
            _installedList.Resize += OnInstalledListResize;
            _installedMenu = new ContextMenuStrip();
            _installedMenu.Renderer = new ThemeToolStripRenderer();
            ToolStripMenuItem setActiveItem = new ToolStripMenuItem("设为当前音源");
            setActiveItem.Click += OnInstalledMenuSetActiveClick;
            ToolStripMenuItem deleteItem = new ToolStripMenuItem("删除音源");
            deleteItem.Click += OnInstalledMenuDeleteClick;
            _installedMenu.Items.Add(setActiveItem);
            _installedMenu.Items.Add(deleteItem);
            _installedMenu.Opening += OnInstalledMenuOpening;
            _installedList.ContextMenuStrip = _installedMenu;
            _installedList.MouseDown += OnInstalledListMouseDown;

            layout.Controls.Add(top, 0, 0);
            layout.Controls.Add(_installedList, 0, 1);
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
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(SetStatus), text);
                return;
            }
            _statusLabel.Text = text ?? "";
            _statusStrip.Refresh();
        }

        private void SetDownloadProgress(int completed, int total)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                BeginInvoke(new Action<int, int>(SetDownloadProgress), completed, total);
                return;
            }
            if (_statusProgress == null) return;
            _statusProgress.Style = ProgressBarStyle.Continuous;
            _statusProgress.Visible = true;
            _statusProgress.Minimum = 0;
            _statusProgress.Maximum = Math.Max(1, total);
            int value = completed;
            if (value < 0) value = 0;
            if (value > _statusProgress.Maximum) value = _statusProgress.Maximum;
            _statusProgress.Value = value;
            _statusStrip.Refresh();
        }

        private void SetOnlineRowState(OnlineSource source, string state)
        {
            if (source == null || _onlineList == null) return;
            source.State = state ?? "";
            foreach (ListViewItem item in _onlineList.Items)
            {
                if (!object.ReferenceEquals(item.Tag, source) || item.SubItems.Count < 4) continue;
                item.SubItems[3].Text = source.State;
                _onlineList.RedrawItems(item.Index, item.Index, false);
                break;
            }
        }

        private void ApplyDownloadNotice(SourceDownloadNotice notice, string verb)
        {
            if (notice == null) return;
            SetOnlineRowState(notice.Source, notice.State);
            SetDownloadProgress(notice.Completed, notice.Total);
            string name = notice.Source != null ? notice.Source.Name : "";
            SetStatus(string.Format("{0}… {1}/{2}  {3}  {4}", verb, notice.Completed, notice.Total, name, notice.State));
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
            Cursor = busy ? Cursors.AppStarting : Cursors.Default;
            if (_statusProgress != null)
            {
                if (busy)
                {
                    _statusProgress.Style = ProgressBarStyle.Marquee;
                    _statusProgress.MarqueeAnimationSpeed = 30;
                    _statusProgress.Visible = true;
                }
                else
                {
                    _statusProgress.Style = ProgressBarStyle.Continuous;
                    _statusProgress.Value = 0;
                    _statusProgress.Visible = false;
                }
            }
            UpdateActions();
            if (_statusStrip != null) _statusStrip.Refresh();
        }

        private void UpdateActions()
        {
            bool idle = !_busy;
            _btnRefreshOnline.Enabled = idle;
            _chkSelectAllRows.Enabled = idle && _onlineList.Items.Count > 0;
            _btnOneClickImport.Enabled = idle;
            _btnOneClickUpdate.Enabled = idle;
            _btnLaunch.Enabled = idle;
            _chkMirror.Enabled = idle;
            SyncOnlineSelectAllCheckBox();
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
            SetStatus("正在下载音源列表…");
            FeedResult feed = await LxCore.LoadFeedAsync();
            PopulateOnlineList(feed);
            SetStatus("在线列表已更新。");
        }

        private void PopulateOnlineList(FeedResult feed)
        {
            _onlineSources = feed.Sources;
            _syncingOnlineSelection = true;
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
            finally
            {
                _onlineList.EndUpdate();
                _syncingOnlineSelection = false;
            }
            string updated = string.IsNullOrEmpty(feed.Updated) ? "" : "｜页面更新于 " + feed.Updated;
            _lblFeedInfo.Text = string.Format("共 {0} 个在线音源{1}｜勾选后点“一键导入”；未勾选则确认后导入全部", _onlineSources.Count, updated);
            UpdateActions();
        }

        private void SyncOnlineSelectAllCheckBox()
        {
            bool allSelected = _onlineList.Items.Count > 0;
            if (allSelected)
            {
                foreach (ListViewItem item in _onlineList.Items)
                {
                    if (!item.Checked) { allSelected = false; break; }
                }
            }
            bool previous = _syncingOnlineSelection;
            _syncingOnlineSelection = true;
            try
            {
                if (_chkSelectAllRows.Checked != allSelected) _chkSelectAllRows.Checked = allSelected;
            }
            finally { _syncingOnlineSelection = previous; }
        }

        private void OnSelectAllRowsChanged(object sender, EventArgs e)
        {
            if (_syncingOnlineSelection || _busy) return;
            bool check = _chkSelectAllRows.Checked;
            _syncingOnlineSelection = true;
            try
            {
                foreach (ListViewItem item in _onlineList.Items) item.Checked = check;
            }
            finally { _syncingOnlineSelection = false; }
            UpdateActions();
        }

        private void CheckAllOnlineRows()
        {
            _syncingOnlineSelection = true;
            try
            {
                foreach (ListViewItem item in _onlineList.Items) item.Checked = true;
                if (!_chkSelectAllRows.Checked) _chkSelectAllRows.Checked = true;
            }
            finally { _syncingOnlineSelection = false; }
        }

        private void OnOnlineItemChecked(object sender, ItemCheckedEventArgs e)
        {
            if (_syncingOnlineSelection) return;
            if (_busy)
            {
                _syncingOnlineSelection = true;
                try { e.Item.Checked = !e.Item.Checked; }
                finally { _syncingOnlineSelection = false; }
                return;
            }
            SyncOnlineSelectAllCheckBox();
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
                        item.BackColor = AppTheme.Current.ActiveRow;
                        item.ForeColor = AppTheme.Current.ActiveText;
                        activeName = entry.Name;
                    }
                    _installedList.Items.Add(item);
                }
                _lblInstalledInfo.Text = "已安装 " + entries.Count + " 个自定义源" +
                    (string.IsNullOrEmpty(activeName) ? "" : "｜当前：" + activeName) +
                    (entries.Count > 0 ? "｜双击可设为当前音源，右键可删除" : "");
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
            if (_onlineList.Items.Count == 0)
            {
                SetBusy(true);
                try
                {
                    SetStatus("正在读取在线音源列表…");
                    await LoadOnlineAsync();
                }
                catch (Exception error)
                {
                    SetStatus("在线列表读取失败：" + error.Message);
                    ShowError("读取在线音源列表失败", error);
                    return;
                }
                finally { SetBusy(false); }
            }

            List<OnlineSource> picked = new List<OnlineSource>();
            foreach (ListViewItem item in _onlineList.Items)
            {
                OnlineSource source = item.Tag as OnlineSource;
                if (item.Checked && source != null) picked.Add(source);
            }
            if (picked.Count == 0)
            {
                if (_onlineSources.Count == 0)
                {
                    SetStatus("在线列表中没有可导入的音源。");
                    MessageBox.Show(this, "在线列表中没有可导入的音源。", "一键导入", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                string question = string.Format(
                    "当前没有勾选任何在线音源。\r\n\r\n是否导入在线列表中的全部 {0} 个音源？",
                    _onlineSources.Count);
                DialogResult answer = MessageBox.Show(this, question, "导入全部音源",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1);
                if (answer != DialogResult.Yes) return;
                CheckAllOnlineRows();
                picked = new List<OnlineSource>(_onlineSources);
            }

            bool restoreRunning = LxCore.IsLxMusicRunning();
            SetBusy(true);
            try
            {
                Progress<string> setupProgress = new Progress<string>(delegate(string text) { SetStatus(text); });
                await PrepareAutomaticWriteAsync(setupProgress);
                foreach (OnlineSource source in picked) SetOnlineRowState(source, "等待下载");
                _downloadDone = 0;
                SetDownloadProgress(0, picked.Count);
                Progress<int> progress = new Progress<int>(delegate(int count) { _downloadDone += count; });
                Progress<SourceDownloadNotice> notices = new Progress<SourceDownloadNotice>(delegate(SourceDownloadNotice notice)
                {
                    ApplyDownloadNotice(notice, "正在下载并校验所选在线音源");
                });
                SetStatus(string.Format("正在下载并校验所选在线音源… 0/{0}", picked.Count));
                List<DownloadResult> results = await LxCore.DownloadManyAsync(picked, progress, _chkMirror.Checked, notices);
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
                ChangeSummary summary = LxCore.ImportDownloaded(_dataDir, results, false, ConfirmUpdateConflicts);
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
                        "LX Music 已安装并可正常启动，但当前还没有已安装的自定义音源。\r\n请先点击“一键导入”。",
                        "没有可更新的音源", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                SetStatus("正在下载音源列表…");
                FeedResult feed = await LxCore.LoadFeedAsync();
                PopulateOnlineList(feed);
                if (_onlineSources.Count == 0)
                {
                    SetStatus("在线列表中没有可用于检查更新的音源。");
                    MessageBox.Show(this, "在线列表中没有可用于检查更新的音源。", "一键更新", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                foreach (OnlineSource source in _onlineSources) SetOnlineRowState(source, "等待下载");
                _downloadDone = 0;
                SetDownloadProgress(0, _onlineSources.Count);
                Progress<int> progress = new Progress<int>(delegate(int count) { _downloadDone += count; });
                Progress<SourceDownloadNotice> notices = new Progress<SourceDownloadNotice>(delegate(SourceDownloadNotice notice)
                {
                    ApplyDownloadNotice(notice, "正在下载并检查更新");
                });
                SetStatus(string.Format("正在下载并检查已安装音源的更新… 0/{0}", _onlineSources.Count));
                List<DownloadResult> results = await LxCore.DownloadManyAsync(_onlineSources, progress, _chkMirror.Checked, notices);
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

        private void ActivateSelectedInstalledSource()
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

        private void OnInstalledItemActivate(object sender, EventArgs e)
        {
            if (_busy || _installedList.SelectedItems.Count == 0) return;
            ActivateSelectedInstalledSource();
        }

        private void OnInstalledListMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Right) return;
            ListViewHitTestInfo hit = _installedList.HitTest(e.Location);
            if (hit.Item == null)
            {
                _installedList.SelectedItems.Clear();
                return;
            }
            if (!hit.Item.Selected)
            {
                _installedList.SelectedItems.Clear();
                hit.Item.Selected = true;
            }
            hit.Item.Focused = true;
        }

        private void OnInstalledMenuOpening(object sender, CancelEventArgs e)
        {
            if (_busy || !SelectItemUnderCursor(_installedList)) e.Cancel = true;
        }

        private void OnInstalledMenuSetActiveClick(object sender, EventArgs e)
        {
            if (_busy) return;
            ActivateSelectedInstalledSource();
        }

        private void OnInstalledMenuDeleteClick(object sender, EventArgs e)
        {
            if (_busy) return;
            DeleteSelectedInstalledSource();
        }

        private void DeleteSelectedInstalledSource()
        {
            if (_installedList.SelectedItems.Count == 0)
            {
                MessageBox.Show(this, "请先在列表中选中一个已安装音源。", "没有选择", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (LxCore.IsLxMusicRunning()) { ShowRunningWarning(); return; }
            ListViewItem selected = _installedList.SelectedItems[0];
            string id = selected.Tag as string;
            string name = selected.SubItems.Count > 1 ? selected.SubItems[1].Text : "";
            bool isActive = selected.SubItems.Count > 3 && selected.SubItems[3].Text == "★ 当前使用";
            if (string.IsNullOrEmpty(id)) return;
            string question = "确定删除已安装音源「" + name + "」？\r\n\r\n" +
                "删除后，这个音源会从 LX Music 的自定义源列表中移除。写入前会自动备份。";
            if (isActive) question += "\r\n它目前是当前音源，删除后会同时清除当前音源设置。";
            if (MessageBox.Show(this, question, "删除音源", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;
            try
            {
                ChangeSummary summary = LxCore.RemoveInstalled(_dataDir, id);
                RefreshInstalledView();
                string message = "已删除「" + name + "」。";
                if (summary.ActiveChanged) message += "\r\n当前音源设置已清除，重新启动 LX Music 后生效。";
                if (summary.Warnings.Count > 0) message += "\r\n\r\n" + string.Join("\r\n", summary.Warnings.ToArray());
                MessageBox.Show(this, message, "删除完成", MessageBoxButtons.OK,
                    summary.Warnings.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
                SetStatus("已删除音源「" + name + "」。");
            }
            catch (Exception error) { ShowError("删除音源失败", error); }
        }

        private void OnOnlineListMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Right) return;
            ListViewHitTestInfo hit = _onlineList.HitTest(e.Location);
            if (hit.Item == null)
            {
                _onlineList.SelectedItems.Clear();
                return;
            }
            if (!hit.Item.Selected)
            {
                _onlineList.SelectedItems.Clear();
                hit.Item.Selected = true;
            }
            hit.Item.Focused = true;
        }

        private void OnOnlineMenuOpening(object sender, CancelEventArgs e)
        {
            if (_busy || !SelectItemUnderCursor(_onlineList)) e.Cancel = true;
        }

        private static bool SelectItemUnderCursor(ListView list)
        {
            Point point = list.PointToClient(Control.MousePosition);
            ListViewHitTestInfo hit = list.HitTest(point);
            if (hit.Item == null) return list.SelectedItems.Count > 0;
            if (!hit.Item.Selected)
            {
                list.SelectedItems.Clear();
                hit.Item.Selected = true;
            }
            hit.Item.Focused = true;
            return true;
        }

        private void OnOnlineMenuQrCodeClick(object sender, EventArgs e)
        {
            if (_busy || _onlineList.SelectedItems.Count == 0) return;
            ListViewItem row = _onlineList.SelectedItems[0];
            OnlineSource source = row.Tag as OnlineSource;
            string name = source != null ? source.Name : (row.SubItems.Count > 1 ? row.SubItems[1].Text : "");
            string url = source != null ? source.OriginalUrl : "";
            if (string.IsNullOrEmpty(url))
            {
                MessageBox.Show(this,
                    "这个在线音源没有可用的原始链接，无法生成二维码。",
                    "无法生成二维码", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try
            {
                using (QrCodeForm dialog = new QrCodeForm(name, url, Icon))
                {
                    dialog.ShowDialog(this);
                }
            }
            catch (Exception error) { ShowError("生成二维码失败", error); }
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

    }
}
