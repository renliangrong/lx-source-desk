using System;
using System.Drawing;
using System.Windows.Forms;
using QRCoder;

namespace LxMusicSourceManager
{
    internal sealed class QrCodeForm : Form
    {
        private readonly string _url;
        private PictureBox _picture;
        private Button _copyButton;
        private Button _closeButton;
        private Label _heading;
        private Label _hint;
        private TextBox _urlBox;
        private TableLayoutPanel _root;

        public QrCodeForm(string sourceName, string url, Icon ownerIcon)
        {
            if (string.IsNullOrEmpty(url)) throw new Exception("音源链接为空，无法生成二维码");
            _url = url;
            Text = "二维码安装";
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(560, 590);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            if (ownerIcon != null) Icon = ownerIcon;
            try { Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point); }
            catch { Font = SystemFonts.MessageBoxFont; }

            _root = new TableLayoutPanel();
            _root.Dock = DockStyle.Fill;
            _root.ColumnCount = 1;
            _root.RowCount = 5;
            _root.Padding = new Padding(18, 14, 18, 12);
            _root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 350F));
            _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F));
            _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F));
            _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));

            _heading = new Label();
            _heading.Dock = DockStyle.Fill;
            _heading.Text = "音源：" + (sourceName ?? "");
            _heading.TextAlign = ContentAlignment.MiddleLeft;
            _heading.AutoEllipsis = true;
            _heading.Font = new Font(Font, FontStyle.Bold);
            _root.Controls.Add(_heading, 0, 0);

            _picture = new PictureBox();
            _picture.Size = new Size(340, 340);
            _picture.Anchor = AnchorStyles.None;
            _picture.BackColor = Color.White;
            _picture.BorderStyle = BorderStyle.FixedSingle;
            _picture.SizeMode = PictureBoxSizeMode.CenterImage;
            _picture.Image = CreateQrBitmap(url, 340);
            _root.Controls.Add(_picture, 0, 1);

            _hint = new Label();
            _hint.Dock = DockStyle.Fill;
            _hint.Text = "用手机扫描二维码获取该音源的原始在线链接，再在 LX Music 的“自定义源管理 → 在线导入”中粘贴导入。\r\n二维码只包含链接，不包含脚本。";
            _hint.TextAlign = ContentAlignment.MiddleLeft;
            _root.Controls.Add(_hint, 0, 2);

            _urlBox = new TextBox();
            _urlBox.Dock = DockStyle.Fill;
            _urlBox.Multiline = true;
            _urlBox.ReadOnly = true;
            _urlBox.WordWrap = false;
            _urlBox.ScrollBars = ScrollBars.Both;
            _urlBox.BorderStyle = BorderStyle.FixedSingle;
            _urlBox.Text = url;
            _urlBox.Select(0, 0);
            _root.Controls.Add(_urlBox, 0, 3);

            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Dock = DockStyle.Fill;
            actions.FlowDirection = FlowDirection.RightToLeft;
            actions.WrapContents = false;
            ThemedButton closeButton = new ThemedButton();
            closeButton.Text = "关闭";
            closeButton.Width = 88;
            closeButton.Height = 32;
            closeButton.DialogResult = DialogResult.Cancel;
            _closeButton = closeButton;
            ThemedButton copyButton = new ThemedButton();
            copyButton.Text = "复制链接";
            copyButton.Width = 100;
            copyButton.Height = 32;
            copyButton.Primary = true;
            copyButton.Margin = new Padding(0, 3, 8, 0);
            copyButton.Click += OnCopyClick;
            _copyButton = copyButton;
            actions.Controls.Add(closeButton);
            actions.Controls.Add(_copyButton);
            _root.Controls.Add(actions, 0, 4);
            CancelButton = closeButton;
            Controls.Add(_root);
            ApplyTheme();
            AppTheme.Changed += OnThemeChanged;
            HandleCreated += delegate { NativeTheme.ApplyWindow(this, AppTheme.Current.IsDark); };
            FormClosed += delegate { AppTheme.Changed -= OnThemeChanged; };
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
            if (_heading != null) _heading.ForeColor = theme.Ink;
            if (_hint != null) _hint.ForeColor = theme.Ink2;
            if (_urlBox != null)
            {
                _urlBox.BackColor = theme.Surface;
                _urlBox.ForeColor = theme.Ink;
                NativeTheme.ApplyScrollbars(_urlBox, theme.IsDark);
            }
            foreach (Control child in _root.Controls)
            {
                FlowLayoutPanel panel = child as FlowLayoutPanel;
                if (panel != null) panel.BackColor = theme.Page;
            }
            ThemedButton copy = _copyButton as ThemedButton;
            if (copy != null) copy.ApplyTheme();
            ThemedButton close = _closeButton as ThemedButton;
            if (close != null) close.ApplyTheme();
            NativeTheme.ApplyWindow(this, theme.IsDark);
        }

        private void OnCopyClick(object sender, EventArgs e)
        {
            try
            {
                Clipboard.SetText(_url);
                _copyButton.Text = "已复制";
            }
            catch (Exception error)
            {
                MessageBox.Show(this, "复制链接失败：\r\n" + error.Message, "复制链接", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        internal static Bitmap CreateQrBitmap(string text, int targetSize)
        {
            try
            {
                using (QRCodeGenerator generator = new QRCodeGenerator())
                using (QRCodeData data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.M))
                {
                    int modules = data.ModuleMatrix.Count;
                    int quietZone = 4;
                    int total = modules + quietZone * 2;
                    int pixelsPerModule = Math.Max(2, targetSize / total);
                    int bitmapSize = total * pixelsPerModule;
                    Bitmap bitmap = new Bitmap(bitmapSize, bitmapSize);
                    using (Graphics graphics = Graphics.FromImage(bitmap))
                    using (SolidBrush dark = new SolidBrush(Color.Black))
                    {
                        graphics.Clear(Color.White);
                        for (int y = 0; y < modules; y++)
                        {
                            for (int x = 0; x < modules; x++)
                            {
                                if (!data.ModuleMatrix[y][x]) continue;
                                graphics.FillRectangle(dark,
                                    (x + quietZone) * pixelsPerModule,
                                    (y + quietZone) * pixelsPerModule,
                                    pixelsPerModule, pixelsPerModule);
                            }
                        }
                    }
                    return bitmap;
                }
            }
            catch (QRCoder.Exceptions.DataTooLongException)
            {
                throw new Exception("这个音源的原始链接太长，无法生成可扫描的二维码。");
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _picture != null && _picture.Image != null)
            {
                Image image = _picture.Image;
                _picture.Image = null;
                image.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
