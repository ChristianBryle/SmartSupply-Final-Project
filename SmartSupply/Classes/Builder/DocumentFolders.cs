using System;
using System.Configuration;
using System.IO;

namespace SmartSupply
{
    internal static class DocumentFolders
    {
        public static string Receipts => Resolve("ReceiptFolder", "Receipts");
        public static string Quotations => Resolve("QuotationFolder", "Quotations");

        private static string Resolve(string settingName, string defaultSubfolder)
        {
            string configured = ConfigurationManager.AppSettings[settingName];
            if (!string.IsNullOrWhiteSpace(configured))
            {
                try
                {
                    // Allows %USERPROFILE%-style variables and paths relative to the program folder.
                    string folder = Environment.ExpandEnvironmentVariables(configured.Trim().Trim('"'));
                    if (!Path.IsPathRooted(folder))
                        folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, folder);
                    folder = Path.GetFullPath(folder);

                    Directory.CreateDirectory(folder);
                    return folder;
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException || ex is ArgumentException)
                {
                    ErrorMessages.Log(ex, $"{settingName} \"{configured}\" can't be used; saving to Documents\\SmartSupply\\{defaultSubfolder} instead");
                }
            }

            string fallback = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "SmartSupply", defaultSubfolder);
            Directory.CreateDirectory(fallback);
            return fallback;
        }
    }
}
