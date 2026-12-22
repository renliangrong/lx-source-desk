using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace LxMusicSourceManager
{
    internal sealed class ThemeColors
    {
        public bool IsDark;
        public Color Page;
        public Color PageAlt;
        public Color Surface;
        public Color Ink;
        public Color Ink2;
        public Color Ink3;
        public Color Line;
        public Color Brand;
        public Color BrandSoft;
        public Color OnBrand;
        public Color BrandHover;
        public Color Header;
        public Color Selection;
        public Color SelectionText;
        public Color ActiveRow;
        public Color ActiveText;
        public Color Secondary;
        public Color SecondaryHover;
        public Color Disabled;
    }

    internal static class AppTheme
    {
        private static ThemeColors _current;
        private static bool _started;
        private static bool? _forcedDark;

        public static event EventHandler Changed;

        public static ThemeColors Current
        {
            get
            {
                if (_current == null) _current = Read();
                return _current;
            }
        }

        public static void Start()
        {
            if (_started) return;
            _started = true;
            _forcedDark = ReadForcedTheme();
            _current = Read();
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
        }

        public static void Stop()
        {
            if (!_started) return;
            _started = false;
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        }

        public static void Refresh()
        {
            ThemeColors next = Read();
            if (_current != null && Same(_current, next)) return;
            _current = next;
            EventHandler handler = Changed;
            if (handler != null) handler(null, EventArgs.Empty);
        }

        private static void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (e.Category != UserPreferenceCategory.General &&
                e.Category != UserPreferenceCategory.Color &&
                e.Category != UserPreferenceCategory.VisualStyle &&
                e.Category != UserPreferenceCategory.Window)
                return;
            Refresh();
        }

        private static bool? ReadForcedTheme()
        {
            string value = Environment.GetEnvironmentVariable("LX_THEME");
            if (string.IsNullOrEmpty(value)) return null;
            if (string.Equals(value, "dark", StringComparison.OrdinalIgnoreCase)) return true;
            if (string.Equals(value, "light", StringComparison.OrdinalIgnoreCase)) return false;
            return null;
        }

        private static ThemeColors Read()
        {
            if (SystemInformation.HighContrast) return HighContrast();
            bool dark = _forcedDark.HasValue ? _forcedDark.Value : SystemPrefersDark();
            return dark ? Dark() : Light();
        }

        private static bool SystemPrefersDark()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (key == null) return false;
                    object value = key.GetValue("AppsUseLightTheme");
                    if (value is int) return ((int)value) == 0;
                }
            }
            catch { }
            return false;
        }

        private static ThemeColors Light()
        {
            ThemeColors theme = new ThemeColors();
            theme.IsDark = false;
            theme.Page = Color.FromArgb(244, 247, 245);
            theme.PageAlt = Color.FromArgb(231, 238, 234);
            theme.Surface = Color.White;
            theme.Ink = Color.FromArgb(20, 36, 28);
            theme.Ink2 = Color.FromArgb(62, 86, 74);
            theme.Ink3 = Color.FromArgb(94, 117, 104);
            theme.Line = Color.FromArgb(214, 224, 218);
            theme.Brand = Color.FromArgb(44, 122, 84);
            theme.BrandSoft = Color.FromArgb(220, 235, 227);
            theme.OnBrand = Color.FromArgb(247, 251, 248);
            theme.BrandHover = Color.FromArgb(35, 100, 69);
            theme.Header = Color.FromArgb(231, 238, 234);
            theme.Selection = Color.FromArgb(220, 235, 227);
            theme.SelectionText = Color.FromArgb(20, 36, 28);
            theme.ActiveRow = Color.FromArgb(220, 235, 227);
            theme.ActiveText = Color.FromArgb(44, 122, 84);
            theme.Secondary = Color.FromArgb(255, 255, 255);
            theme.SecondaryHover = Color.FromArgb(231, 238, 234);
            theme.Disabled = Color.FromArgb(148, 166, 156);
            return theme;
        }

        private static ThemeColors Dark()
        {
            ThemeColors theme = new ThemeColors();
            theme.IsDark = true;
            theme.Page = Color.FromArgb(13, 23, 18);
            theme.PageAlt = Color.FromArgb(20, 32, 25);
            theme.Surface = Color.FromArgb(20, 32, 25);
            theme.Ink = Color.FromArgb(234, 242, 237);
            theme.Ink2 = Color.FromArgb(174, 193, 181);
            theme.Ink3 = Color.FromArgb(130, 152, 139);
            theme.Line = Color.FromArgb(42, 62, 52);
            theme.Brand = Color.FromArgb(143, 196, 169);
            theme.BrandSoft = Color.FromArgb(27, 51, 39);
            theme.OnBrand = Color.FromArgb(11, 22, 16);
            theme.BrandHover = Color.FromArgb(167, 216, 190);
            theme.Header = Color.FromArgb(27, 51, 39);
            theme.Selection = Color.FromArgb(27, 51, 39);
            theme.SelectionText = Color.FromArgb(234, 242, 237);
            theme.ActiveRow = Color.FromArgb(27, 51, 39);
            theme.ActiveText = Color.FromArgb(143, 196, 169);
            theme.Secondary = Color.FromArgb(27, 42, 34);
            theme.SecondaryHover = Color.FromArgb(36, 56, 46);
            theme.Disabled = Color.FromArgb(110, 128, 118);
            return theme;
        }

        private static ThemeColors HighContrast()
        {
            ThemeColors theme = new ThemeColors();
            theme.IsDark = false;
            theme.Page = SystemColors.Window;
            theme.PageAlt = SystemColors.Control;
            theme.Surface = SystemColors.Window;
            theme.Ink = SystemColors.WindowText;
            theme.Ink2 = SystemColors.WindowText;
            theme.Ink3 = SystemColors.GrayText;
            theme.Line = SystemColors.WindowText;
            theme.Brand = SystemColors.Highlight;
            theme.BrandSoft = SystemColors.Highlight;
            theme.OnBrand = SystemColors.HighlightText;
            theme.BrandHover = SystemColors.HotTrack;
            theme.Header = SystemColors.Control;
            theme.Selection = SystemColors.Highlight;
            theme.SelectionText = SystemColors.HighlightText;
            theme.ActiveRow = SystemColors.Highlight;
            theme.ActiveText = SystemColors.HighlightText;
            theme.Secondary = SystemColors.Control;
            theme.SecondaryHover = SystemColors.ControlLight;
            theme.Disabled = SystemColors.GrayText;
            return theme;
        }

        private static bool Same(ThemeColors a, ThemeColors b)
        {
            return a.IsDark == b.IsDark && a.Page.ToArgb() == b.Page.ToArgb() && a.Ink.ToArgb() == b.Ink.ToArgb();
        }
    }

    internal static class NativeTheme
    {
        private const int DwmwaUseImmersiveDarkMode = 20;
        private const int DwmwaUseImmersiveDarkModeBefore20H1 = 19;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hwnd, string pszSubAppName, string pszSubIdList);

        public static void ApplyWindow(Form form, bool dark)
        {
            if (form == null || !form.IsHandleCreated) return;
            int useDark = dark ? 1 : 0;
            try
            {
                if (DwmSetWindowAttribute(form.Handle, DwmwaUseImmersiveDarkMode, ref useDark, sizeof(int)) != 0)
                    DwmSetWindowAttribute(form.Handle, DwmwaUseImmersiveDarkModeBefore20H1, ref useDark, sizeof(int));
            }
            catch { }
        }

        public static void ApplyScrollbars(Control control, bool dark)
        {
            if (control == null || !control.IsHandleCreated) return;
            try { SetWindowTheme(control.Handle, dark ? "DarkMode_Explorer" : "Explorer", null); }
            catch { }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll")]
        public static extern bool GetClientRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll", EntryPoint = "SendMessage")]
        private static extern IntPtr SendMessagePtr(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", EntryPoint = "SendMessage")]
        private static extern IntPtr SendMessageRect(IntPtr hWnd, int msg, IntPtr wParam, ref RECT lParam);

        public static IntPtr ListHeader(IntPtr listHandle)
        {
            return SendMessagePtr(listHandle, 0x101F, IntPtr.Zero, IntPtr.Zero);
        }

        public static bool GetHeaderItemRect(IntPtr header, int index, out RECT rect)
        {
            rect = new RECT();
            return SendMessageRect(header, 0x1207, new IntPtr(index), ref rect) != IntPtr.Zero;
        }
    }

    internal sealed class ThemeToolStripRenderer : ToolStripProfessionalRenderer
    {
        public ThemeToolStripRenderer() : base(new ThemeColorTable()) { RoundedEdges = false; }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            ThemeColors theme = AppTheme.Current;
            using (Pen pen = new Pen(theme.Line))
                e.Graphics.DrawLine(pen, 0, 0, e.ToolStrip.Width, 0);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            ThemeColors theme = AppTheme.Current;
            e.TextColor = e.Item.Enabled ? (e.Item.ForeColor.IsEmpty ? theme.Ink : e.Item.ForeColor) : theme.Disabled;
            base.OnRenderItemText(e);
        }
    }

    internal sealed class ThemeColorTable : ProfessionalColorTable
    {
        public override Color ToolStripGradientBegin { get { return AppTheme.Current.PageAlt; } }
        public override Color ToolStripGradientMiddle { get { return AppTheme.Current.PageAlt; } }
        public override Color ToolStripGradientEnd { get { return AppTheme.Current.PageAlt; } }
        public override Color StatusStripGradientBegin { get { return AppTheme.Current.PageAlt; } }
        public override Color StatusStripGradientEnd { get { return AppTheme.Current.PageAlt; } }
        public override Color MenuStripGradientBegin { get { return AppTheme.Current.Surface; } }
        public override Color MenuStripGradientEnd { get { return AppTheme.Current.Surface; } }
        public override Color MenuItemSelected { get { return AppTheme.Current.BrandSoft; } }
        public override Color MenuItemSelectedGradientBegin { get { return AppTheme.Current.BrandSoft; } }
        public override Color MenuItemSelectedGradientEnd { get { return AppTheme.Current.BrandSoft; } }
        public override Color MenuItemBorder { get { return AppTheme.Current.Brand; } }
        public override Color MenuBorder { get { return AppTheme.Current.Line; } }
        public override Color ImageMarginGradientBegin { get { return AppTheme.Current.Surface; } }
        public override Color ImageMarginGradientMiddle { get { return AppTheme.Current.Surface; } }
        public override Color ImageMarginGradientEnd { get { return AppTheme.Current.Surface; } }
        public override Color ToolStripDropDownBackground { get { return AppTheme.Current.Surface; } }
        public override Color SeparatorDark { get { return AppTheme.Current.Line; } }
        public override Color SeparatorLight { get { return AppTheme.Current.Line; } }
    }

    internal sealed class ThemedTabControl : TabControl
    {
        public ThemedTabControl()
        {
            DrawMode = TabDrawMode.OwnerDrawFixed;
            SizeMode = TabSizeMode.Fixed;
            ItemSize = new Size(128, 34);
            Padding = new Point(16, 6);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg != 0x000F && m.Msg != 0x0317) return;
            if (!IsHandleCreated) return;
            using (Graphics g = Graphics.FromHwnd(Handle))
                PaintChrome(g);
        }

        private void PaintChrome(Graphics g)
        {
            ThemeColors theme = AppTheme.Current;
            Rectangle page = DisplayRectangle;
            using (SolidBrush pageBrush = new SolidBrush(theme.Page))
            {
                g.FillRectangle(pageBrush, 0, 0, Width, Math.Max(0, page.Top));
                g.FillRectangle(pageBrush, 0, page.Bottom, Width, Math.Max(0, Height - page.Bottom));
                g.FillRectangle(pageBrush, 0, page.Top, Math.Max(0, page.Left), page.Height);
                g.FillRectangle(pageBrush, page.Right, page.Top, Math.Max(0, Width - page.Right), page.Height);
            }
            for (int i = 0; i < TabCount; i++) DrawTab(g, i, theme);
        }

        private void DrawTab(Graphics g, int index, ThemeColors theme)
        {
            Rectangle bounds = GetTabRect(index);
            bool selected = index == SelectedIndex;
            Color back = selected ? theme.Surface : theme.PageAlt;
            Color text = selected ? theme.Brand : theme.Ink2;
            using (SolidBrush brush = new SolidBrush(back))
                g.FillRectangle(brush, bounds);
            if (selected)
            {
                using (Pen pen = new Pen(theme.Brand, 2))
                    g.DrawLine(pen, bounds.Left + 8, bounds.Bottom - 2, bounds.Right - 8, bounds.Bottom - 2);
            }
            TextRenderer.DrawText(g, TabPages[index].Text, Font, bounds, text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    internal sealed class ThemedListView : ListView
    {
        private readonly ImageList _checkSpace = new ImageList();

        public ThemedListView()
        {
            OwnerDraw = true;
            DoubleBuffered = true;
            GridLines = false;
            BorderStyle = BorderStyle.FixedSingle;
            _checkSpace.ImageSize = new Size(16, 16);
            _checkSpace.ColorDepth = ColorDepth.Depth32Bit;
            DrawColumnHeader += OnDrawColumnHeader;
            DrawItem += OnDrawItem;
            DrawSubItem += OnDrawSubItem;
        }

        protected override void OnCreateControl()
        {
            base.OnCreateControl();
            if (CheckBoxes && StateImageList == null) StateImageList = _checkSpace;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeTheme.ApplyScrollbars(this, AppTheme.Current.IsDark);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == 0x000F || m.Msg == 0x0014 || m.Msg == 0x0317) PaintHeaderTail();
        }

        private void PaintHeaderTail()
        {
            if (!IsHandleCreated || Columns.Count == 0) return;
            IntPtr header = NativeTheme.ListHeader(Handle);
            if (header == IntPtr.Zero) return;
            NativeTheme.RECT client;
            if (!NativeTheme.GetClientRect(header, out client)) return;
            NativeTheme.RECT last;
            if (!NativeTheme.GetHeaderItemRect(header, Columns.Count - 1, out last)) return;
            if (last.Right >= client.Right) return;
            using (Graphics g = Graphics.FromHwnd(header))
            using (SolidBrush brush = new SolidBrush(AppTheme.Current.Header))
                g.FillRectangle(brush, last.Right, client.Top, client.Right - last.Right, client.Bottom - client.Top);
        }

        public void ApplyTheme()
        {
            ThemeColors theme = AppTheme.Current;
            BackColor = theme.Surface;
            ForeColor = theme.Ink;
            NativeTheme.ApplyScrollbars(this, theme.IsDark);
            Invalidate();
        }

        private void OnDrawColumnHeader(object sender, DrawListViewColumnHeaderEventArgs e)
        {
            ThemeColors theme = AppTheme.Current;
            using (SolidBrush brush = new SolidBrush(theme.Header))
                e.Graphics.FillRectangle(brush, e.Bounds);
            using (Pen pen = new Pen(theme.Line))
            {
                e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
                e.Graphics.DrawLine(pen, e.Bounds.Right - 1, e.Bounds.Top + 4, e.Bounds.Right - 1, e.Bounds.Bottom - 5);
            }
            Rectangle text = Rectangle.Inflate(e.Bounds, -8, 0);
            TextRenderer.DrawText(e.Graphics, e.Header.Text, Font, text, theme.Ink2,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private void OnDrawItem(object sender, DrawListViewItemEventArgs e)
        {
            ThemeColors theme = AppTheme.Current;
            Color back = RowBack(e.Item, theme);
            using (SolidBrush brush = new SolidBrush(back))
                e.Graphics.FillRectangle(brush, e.Bounds);
            if (CheckBoxes) DrawCheck(e.Graphics, CheckBoxBounds(e.Item), e.Item.Checked, theme);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            ListViewItem hit = null;
            bool before = false;
            bool onCheck = false;
            if (CheckBoxes && e.Button == MouseButtons.Left)
            {
                hit = GetItemAt(e.X, e.Y);
                if (hit != null && CheckBoxBounds(hit).Contains(e.Location))
                {
                    onCheck = true;
                    before = hit.Checked;
                }
            }
            base.OnMouseDown(e);
            if (onCheck && hit != null && hit.Checked == before) hit.Checked = !before;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _checkSpace.Dispose();
            base.Dispose(disposing);
        }

        private Rectangle CheckBoxBounds(ListViewItem item)
        {
            int size = 14;
            Rectangle row = item.Bounds;
            int left = row.Left + 6;
            if (item.SubItems.Count > 0 && item.SubItems[0].Bounds.Left > row.Left + 8)
                left = row.Left + Math.Max(4, (item.SubItems[0].Bounds.Left - row.Left - size) / 2);
            return new Rectangle(left, row.Top + Math.Max(0, (row.Height - size) / 2), size, size);
        }

        private void OnDrawSubItem(object sender, DrawListViewSubItemEventArgs e)
        {
            if (e.Bounds.Width <= 0 || e.Bounds.Height <= 0) return;
            ThemeColors theme = AppTheme.Current;
            Color back = RowBack(e.Item, theme);
            Color text = RowText(e.Item, theme);
            using (SolidBrush brush = new SolidBrush(back))
                e.Graphics.FillRectangle(brush, e.Bounds);
            using (Pen pen = new Pen(theme.Line))
                e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            Rectangle bounds = Rectangle.Inflate(e.Bounds, -6, 0);
            if (CheckBoxes && e.ColumnIndex == 0 && e.Bounds.Left <= e.Item.Bounds.Left + 8)
            {
                Rectangle box = CheckBoxBounds(e.Item);
                DrawCheck(e.Graphics, box, e.Item.Checked, theme);
                bounds = new Rectangle(box.Right + 6, e.Bounds.Top, Math.Max(0, e.Bounds.Right - box.Right - 10), e.Bounds.Height);
            }
            string cell = e.SubItem != null ? (e.SubItem.Text ?? "") : "";
            TextRenderer.DrawText(e.Graphics, cell, Font, bounds, text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private static Color RowBack(ListViewItem item, ThemeColors theme)
        {
            if (item.Selected) return theme.Selection;
            if (item.BackColor.ToArgb() != Color.Empty.ToArgb() && item.BackColor.ToArgb() != theme.Surface.ToArgb() && item.BackColor.A == 255 && item.UseItemStyleForSubItems)
            {
                if (IsActiveRow(item)) return theme.ActiveRow;
            }
            if (IsActiveRow(item)) return theme.ActiveRow;
            return theme.Surface;
        }

        private static Color RowText(ListViewItem item, ThemeColors theme)
        {
            if (!item.ListView.Enabled) return theme.Disabled;
            if (IsActiveRow(item)) return theme.ActiveText;
            if (item.Selected) return theme.SelectionText;
            return theme.Ink;
        }

        private static bool IsActiveRow(ListViewItem item)
        {
            return item.SubItems.Count > 3 && item.SubItems[3].Text == "★ 当前使用";
        }

        private static void DrawCheck(Graphics g, Rectangle box, bool isChecked, ThemeColors theme)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush fill = new SolidBrush(isChecked ? theme.Brand : theme.Surface))
            using (Pen border = new Pen(isChecked ? theme.Brand : theme.Ink3))
            {
                g.FillRectangle(fill, box);
                g.DrawRectangle(border, box.X, box.Y, box.Width - 1, box.Height - 1);
            }
            if (!isChecked) return;
            using (Pen mark = new Pen(theme.OnBrand, 1.6f))
            {
                g.DrawLines(mark, new Point[]
                {
                    new Point(box.Left + 3, box.Top + 7),
                    new Point(box.Left + 6, box.Top + 10),
                    new Point(box.Left + 11, box.Top + 3)
                });
            }
            g.SmoothingMode = SmoothingMode.None;
        }
    }

    internal sealed class ThemedButton : Button
    {
        private bool _primary;
        private bool _hover;

        public bool Primary
        {
            get { return _primary; }
            set { _primary = value; ApplyTheme(); }
        }

        public ThemedButton()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 1;
            UseVisualStyleBackColor = false;
            Cursor = Cursors.Hand;
            MouseEnter += delegate { _hover = true; ApplyTheme(); };
            MouseLeave += delegate { _hover = false; ApplyTheme(); };
            EnabledChanged += delegate { ApplyTheme(); };
        }

        public void ApplyTheme()
        {
            ThemeColors theme = AppTheme.Current;
            if (!Enabled)
            {
                BackColor = theme.PageAlt;
                ForeColor = theme.Disabled;
                FlatAppearance.BorderColor = theme.Line;
                FlatAppearance.MouseOverBackColor = theme.PageAlt;
                FlatAppearance.MouseDownBackColor = theme.PageAlt;
                return;
            }
            if (_primary)
            {
                BackColor = _hover ? theme.BrandHover : theme.Brand;
                ForeColor = theme.OnBrand;
                FlatAppearance.BorderColor = BackColor;
                FlatAppearance.MouseOverBackColor = theme.BrandHover;
                FlatAppearance.MouseDownBackColor = theme.BrandHover;
            }
            else
            {
                BackColor = _hover ? theme.SecondaryHover : theme.Secondary;
                ForeColor = theme.Ink;
                FlatAppearance.BorderColor = theme.Line;
                FlatAppearance.MouseOverBackColor = theme.SecondaryHover;
                FlatAppearance.MouseDownBackColor = theme.SecondaryHover;
            }
        }
    }

    internal sealed class ThemedCheckBox : CheckBox
    {
        public ThemedCheckBox()
        {
            AutoSize = true;
            FlatStyle = FlatStyle.Flat;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        public void ApplyTheme()
        {
            ThemeColors theme = AppTheme.Current;
            BackColor = theme.Page;
            ForeColor = Enabled ? theme.Ink : theme.Disabled;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ThemeColors theme = AppTheme.Current;
            e.Graphics.Clear(Parent != null ? Parent.BackColor : theme.Page);
            int size = 14;
            Rectangle box = new Rectangle(0, Math.Max(0, (Height - size) / 2), size, size);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush fill = new SolidBrush(Checked ? theme.Brand : theme.Surface))
            using (Pen border = new Pen(Checked ? theme.Brand : theme.Ink3))
            {
                e.Graphics.FillRectangle(fill, box);
                e.Graphics.DrawRectangle(border, box.X, box.Y, box.Width - 1, box.Height - 1);
            }
            if (Checked)
            {
                using (Pen mark = new Pen(theme.OnBrand, 1.6f))
                {
                    e.Graphics.DrawLines(mark, new Point[]
                    {
                        new Point(box.Left + 3, box.Top + 7),
                        new Point(box.Left + 6, box.Top + 10),
                        new Point(box.Left + 11, box.Top + 3)
                    });
                }
            }
            e.Graphics.SmoothingMode = SmoothingMode.None;
            Rectangle text = new Rectangle(size + 6, 0, Math.Max(0, Width - size - 6), Height);
            TextRenderer.DrawText(e.Graphics, Text, Font, text, Enabled ? theme.Ink : theme.Disabled,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            Size text = TextRenderer.MeasureText(Text, Font);
            return new Size(text.Width + 24, Math.Max(22, text.Height + 4));
        }
    }
}
