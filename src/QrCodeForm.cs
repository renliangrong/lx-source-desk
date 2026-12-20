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
            BackColor = Color.FromArgb(246, 247, 249);
            if (ownerIcon != null) Icon = ownerIcon;
            try { Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point); }
            catch { Font = SystemFonts.MessageBoxFont; }

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 5;
            root.Padding = new Padding(18, 14, 18, 12);
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 350F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));

            Label heading = new Label();
            heading.Dock = DockStyle.Fill;
            heading.Text = "音源：" + (sourceName ?? "");
            heading.TextAlign = ContentAlignment.MiddleLeft;
            heading.AutoEllipsis = true;
            heading.Font = new Font(Font, FontStyle.Bold);
            root.Controls.Add(heading, 0, 0);

            _picture = new PictureBox();
            _picture.Size = new Size(340, 340);
            _picture.Anchor = AnchorStyles.None;
            _picture.BackColor = Color.White;
            _picture.BorderStyle = BorderStyle.FixedSingle;
            _picture.SizeMode = PictureBoxSizeMode.CenterImage;
            _picture.Image = CreateQrBitmap(url, 340);
            root.Controls.Add(_picture, 0, 1);

            Label hint = new Label();
            hint.Dock = DockStyle.Fill;
            hint.Text = "用手机扫描二维码获取该音源的原始在线链接，再在 LX Music 的“自定义源管理 → 在线导入”中粘贴导入。\r\n二维码只包含链接，不包含脚本。";
            hint.TextAlign = ContentAlignment.MiddleLeft;
            root.Controls.Add(hint, 0, 2);

            TextBox urlBox = new TextBox();
            urlBox.Dock = DockStyle.Fill;
            urlBox.Multiline = true;
            urlBox.ReadOnly = true;
            urlBox.WordWrap = false;
            urlBox.ScrollBars = ScrollBars.Both;
            urlBox.BackColor = Color.White;
            urlBox.Text = url;
            urlBox.Select(0, 0);
            root.Controls.Add(urlBox, 0, 3);

            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Dock = DockStyle.Fill;
            actions.FlowDirection = FlowDirection.RightToLeft;
            actions.WrapContents = false;
            Button closeButton = new Button();
            closeButton.Text = "关闭";
            closeButton.Width = 88;
            closeButton.Height = 32;
            closeButton.DialogResult = DialogResult.Cancel;
            _copyButton = new Button();
            _copyButton.Text = "复制链接";
            _copyButton.Width = 100;
            _copyButton.Height = 32;
            _copyButton.Margin = new Padding(0, 3, 8, 0);
            _copyButton.Click += OnCopyClick;
            actions.Controls.Add(closeButton);
            actions.Controls.Add(_copyButton);
            root.Controls.Add(actions, 0, 4);
            CancelButton = closeButton;
            Controls.Add(root);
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
