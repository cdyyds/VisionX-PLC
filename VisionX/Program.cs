using System;
using System.Windows.Forms;
using VisionX.Data;

namespace VisionX
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // 全局异常兜底：记录日志，避免线程异常导致进程静默退出
            Application.ThreadException += delegate (object s, System.Threading.ThreadExceptionEventArgs e)
            {
                Logger.Error("系统", "UI线程异常: " + e.Exception);
                MessageBox.Show(e.Exception.Message, "VisionX 运行异常", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            AppDomain.CurrentDomain.UnhandledException += delegate (object s, UnhandledExceptionEventArgs e)
            {
                Logger.Error("系统", "未处理异常: " + e.ExceptionObject);
            };

            Logger.Info("系统", "程序启动");

            Application.Run(new UI.MainForm());

            Logger.Info("系统", "程序退出");
        }
    }
}
