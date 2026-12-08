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
                    Directory.CreateDirectory(configured);
                    return configured;
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException || ex is ArgumentException)
                {
                }
            }

            string fallback = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "SmartSupply", defaultSubfolder);
            Directory.CreateDirectory(fallback);
            return fallback;
        }
    }
}
