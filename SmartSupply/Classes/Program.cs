using System;
using System.Threading;
using System.Windows.Forms;

namespace SmartSupply
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += OnThreadException;
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Login());
        }

        private static void OnThreadException(object sender, ThreadExceptionEventArgs e)
        {
            ErrorMessages.Show(e.Exception, "finish that action, but SmartSupply is still running", "SmartSupply");
        }

        private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            Exception ex = e.ExceptionObject as Exception ?? new Exception("Unknown error");
            ErrorMessages.Show(ex, "continue, so SmartSupply has to close", "SmartSupply");
        }
    }
}
