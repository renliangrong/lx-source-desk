using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace LxMusicSourceManager
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            AppTheme.Start();
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
            {
                MessageBox.Show("程序遇到未处理的错误：\r\n\r\n" + e.Exception.Message,
                    "LX Music 音源管理器", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };

            string dataDir = null;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--data-dir" && i + 1 < args.Length)
                {
                    dataDir = args[i + 1];
                    i++;
                }
                else if (args[i].StartsWith("--data-dir=", StringComparison.OrdinalIgnoreCase))
                {
                    dataDir = args[i].Substring("--data-dir=".Length);
                }
            }
            if (string.IsNullOrEmpty(dataDir)) dataDir = Environment.GetEnvironmentVariable("LX_MUSIC_DATA_DIR");
            if (string.IsNullOrEmpty(dataDir)) dataDir = LxCore.DefaultDataDirectory();
            try { dataDir = LxCore.NormalizeDataDirectory(dataDir); }
            catch (Exception error)
            {
                MessageBox.Show("数据目录无效：\r\n" + dataDir + "\r\n\r\n" + error.Message,
                    "LX Music 音源管理器", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            try { Application.Run(new MainForm(dataDir)); }
            finally { AppTheme.Stop(); }
        }
    }
}
