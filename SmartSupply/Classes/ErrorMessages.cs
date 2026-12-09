using System;
using System.ComponentModel;
using System.Data.SqlClient;
using System.Drawing.Printing;
using System.IO;
using System.Windows.Forms;

namespace SmartSupply
{
    internal static class ErrorMessages
    {
        public static string LogPath =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SmartSupply", "error.log");

        public static void Show(Exception ex, string action, string title)
        {
            Log(ex, title + ": " + action);
            MessageBox.Show(
                "Could not " + action + ".\n\n" + Reason(ex) + "\n\nIf this keeps happening, send the error log to your administrator:\n" + LogPath,
                title, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        public static void Log(Exception ex, string context)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
                File.AppendAllText(LogPath,
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {context}{Environment.NewLine}{ex}{Environment.NewLine}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        private static string Reason(Exception ex)
        {
            if (ex is SqlException sql)
            {
                switch (sql.Number)
                {
                    case 2627:
                    case 2601:
                        return "That name is already in use.";
                    case 547:
                        return "This item is still linked to other records.";
                    case 8152:
                    case 2628:
                        return "One of the entries is too long.";
                    case 1205:
                        return "Someone else was saving at the same time. Please try again.";
                    case -2:
                        return "The database took too long to respond. Please try again.";
                    case -1:
                    case 2:
                    case 53:
                    case 233:
                    case 4060:
                    case 10054:
                    case 10060:
                    case 18456:
                        return "SmartSupply can't connect to the database. Check that SQL Server is running.";
                    default:
                        return "The database couldn't complete the request. Please try again.";
                }
            }
            if (ex is IOException || ex is UnauthorizedAccessException)
                return "The file couldn't be saved. Check that the folder exists and the file isn't open in another program.";
            if (ex is ReceiptPrinterNotFoundException)
                return ex.Message;
            if (ex is InvalidPrinterException)
                return "No printer was found. Install a printer and set it as the Windows default, or set ReceiptPrinter in App.config to the exact printer name.";
            if (ex is Win32Exception)
                return "The printer couldn't be reached. Check that it is turned on, connected and not paused.";
            return "An unexpected problem occurred.";
        }
    }
}
