using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;

namespace SmartSupply
{
    /// <summary>
    /// Builds the same receipt as <see cref="ReceiptBuilder"/>, but sends it straight to a printer
    /// instead of a PDF file. Printing directly avoids needing a PDF program (Adobe Reader etc.)
    /// that supports the Windows "print" command, which Edge on Windows 10/11 does not.
    /// For this builder, Save(...) takes a printer name; null or empty means the Windows default printer.
    /// </summary>
    internal sealed class ReceiptPrintBuilder : IDocumentBuilder
    {
        private enum RowKind { Text, Separator, Gap }

        private sealed class Row
        {
            public RowKind Kind;
            public string Left;
            public string Right;
            public Font Font;
            public bool Center;
            public bool Wrap;
        }

        // Thermal receipt paper is 80 mm wide with about 72 mm printable.
        private const float ReceiptWidthMm = 72f;

        private readonly List<Row> rows = new List<Row>();
        private Font title, bold, normal;
        private string documentTitle;
        private int nextRow;

        /// <summary>
        /// Where to save the file when the printer is a "print to PDF" printer
        /// (e.g. Microsoft Print to PDF). Setting this stops Windows from showing the Save As box.
        /// </summary>
        public string PrintFileName { get; set; }

        /// <summary>The file actually written by a print-to-PDF printer, or null for a real printer.</summary>
        public string SavedFile { get; private set; }

        /// <summary>When true, the Windows Print window opens so the cashier can choose the printer.</summary>
        public bool ShowPrintDialog { get; set; }

        /// <summary>Window that owns the Print window.</summary>
        public IWin32Window Owner { get; set; }

        public void Reset(string documentTitle)
        {
            DisposeFonts();
            rows.Clear();
            nextRow = 0;
            this.documentTitle = documentTitle;

            title = new Font("Segoe UI", 11f, FontStyle.Bold);
            bold = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            normal = new Font("Segoe UI", 8f, FontStyle.Regular);
        }

        public void BuildHeader(string number, DateTime date, string createdBy)
        {
            Separator();
            Centered("SMARTSUPPLY", title);
            Centered("SALES RECEIPT", bold);
            Separator();
            Text("Receipt no.:", number, normal);
            Text("Date:", date.ToString("yyyy-MM-dd HH:mm"), normal);
            Separator();
        }

        public void BuildItems(IEnumerable<DocumentLine> lines)
        {
            foreach (DocumentLine line in lines)
            {
                rows.Add(new Row { Kind = RowKind.Text, Left = line.Product.ToUpper(), Font = bold, Wrap = true });
                Text($"{line.Quantity} x {line.UnitPrice:N2}", line.Amount.ToString("N2"), normal);
                Gap();
            }
        }

        public void BuildTotals(decimal total)
        {
            Separator();
            Text("Subtotal", total.ToString("N2"), normal);
            Separator();
            Text("TOTAL AMOUNT", Money.Peso(total), bold);
        }

        public void BuildPayment(decimal cashReceived, decimal change)
        {
            Text("Cash Received", Money.Peso(cashReceived), normal);
            Text("Change", Money.Peso(change), normal);
        }

        public void BuildFooter()
        {
            Separator();
            Centered("Thank you for your purchase!", normal);
        }

        /// <summary>
        /// Prints the receipt. Returns the name of the printer it was sent to,
        /// or null if the cashier clicked Cancel in the Print window.
        /// </summary>
        public string Save(string printerName)
        {
            using (var doc = new PrintDocument())
            {
                doc.PrinterSettings.PrinterName = ChoosePrinter(printerName);
                doc.DocumentName = documentTitle ?? "Receipt";
                doc.OriginAtMargins = false;
                doc.DefaultPageSettings.Margins = new Margins(10, 10, 10, 10);
                doc.BeginPrint += (s, e) => nextRow = 0; // runs for the preview and for the real print
                doc.PrintPage += PrintPage;
                SavedFile = null;

                if (ShowPrintDialog)
                {
                    // SmartSupply's own Print window with a preview (the Windows 11 one can't preview this app).
                    using (var dialog = new ReceiptPrintPreview(doc, PrintFileName))
                    {
                        if (dialog.ShowDialog(Owner) != DialogResult.OK || dialog.SelectedPrinter == null)
                            return null;

                        doc.PrinterSettings.PrinterName = dialog.SelectedPrinter;
                        doc.PrinterSettings.Copies = dialog.Copies;
                    }
                }

                // Microsoft Print to PDF (and similar) normally asks where to save.
                // Give it the receipt file name so it saves straight into the receipt folder.
                if (IsPdfPrinter(doc.PrinterSettings.PrinterName) && !string.IsNullOrWhiteSpace(PrintFileName))
                {
                    doc.PrinterSettings.PrintToFile = true;
                    doc.PrinterSettings.PrintFileName = PrintFileName;
                    SavedFile = PrintFileName;
                }

                // Hides the "Printing page 1 of 1" popup.
                doc.PrintController = new StandardPrintController();
                doc.Print();
                return doc.PrinterSettings.PrinterName;
            }
        }

        /// <summary>
        /// Picks the printer: the ReceiptPrinter setting if it exists, otherwise the Windows default,
        /// otherwise Microsoft Print to PDF (or any other PDF printer), otherwise the first installed printer.
        /// </summary>
        private static string ChoosePrinter(string configured)
        {
            var installed = new List<string>();
            foreach (string name in PrinterSettings.InstalledPrinters)
                installed.Add(name);

            if (!string.IsNullOrWhiteSpace(configured))
            {
                string match = installed.Find(p => string.Equals(p, configured.Trim(), StringComparison.OrdinalIgnoreCase));
                if (match != null)
                    return match;
            }

            var defaults = new PrinterSettings(); // Windows default printer
            if (defaults.IsValid && !string.IsNullOrEmpty(defaults.PrinterName))
                return defaults.PrinterName;

            string pdf = installed.Find(p => string.Equals(p, "Microsoft Print to PDF", StringComparison.OrdinalIgnoreCase))
                         ?? installed.Find(IsPdfPrinter);
            if (pdf != null)
                return pdf;

            if (installed.Count > 0)
                return installed[0];

            throw new ReceiptPrinterNotFoundException(configured, installed);
        }

        public static bool IsPdfPrinter(string printerName) =>
            printerName != null && printerName.IndexOf("PDF", StringComparison.OrdinalIgnoreCase) >= 0;

        private void PrintPage(object sender, PrintPageEventArgs e)
        {
            Graphics g = e.Graphics;
            g.PageUnit = GraphicsUnit.Display; // 1/100 inch, same units as the margin bounds

            RectangleF area = e.MarginBounds;
            float receiptWidth = ReceiptWidthMm / 25.4f * 100f;
            float width = Math.Min(area.Width, receiptWidth);
            float left = area.Left;
            float right = left + width;
            float y = area.Top;

            using (var pen = new Pen(Color.Black, 1f) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash })
            using (var centered = new StringFormat { Alignment = StringAlignment.Center })
            using (var leftFmt = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            using (var wrapFmt = new StringFormat { Trimming = StringTrimming.Word })
            {
                while (nextRow < rows.Count)
                {
                    Row row = rows[nextRow];
                    float height = RowHeight(g, row, width);

                    if (y + height > area.Bottom && y > area.Top)
                    {
                        e.HasMorePages = true;
                        return;
                    }

                    switch (row.Kind)
                    {
                        case RowKind.Separator:
                            g.DrawLine(pen, left, y + height / 2, right, y + height / 2);
                            break;
                        case RowKind.Gap:
                            break;
                        default:
                            if (row.Wrap)
                            {
                                g.DrawString(row.Left, row.Font, Brushes.Black, new RectangleF(left, y, width, height), wrapFmt);
                            }
                            else if (row.Center)
                            {
                                g.DrawString(row.Left, row.Font, Brushes.Black, new RectangleF(left, y, width, height), centered);
                            }
                            else
                            {
                                float rightWidth = 0;
                                if (!string.IsNullOrEmpty(row.Right))
                                {
                                    rightWidth = g.MeasureString(row.Right, row.Font).Width;
                                    g.DrawString(row.Right, row.Font, Brushes.Black, right - rightWidth, y);
                                }
                                g.DrawString(row.Left ?? string.Empty, row.Font, Brushes.Black,
                                    new RectangleF(left, y, Math.Max(10, width - rightWidth - 4), height), leftFmt);
                            }
                            break;
                    }

                    y += height;
                    nextRow++;
                }
            }

            e.HasMorePages = false;
        }

        private float RowHeight(Graphics g, Row row, float width)
        {
            switch (row.Kind)
            {
                case RowKind.Separator: return 10f;
                case RowKind.Gap: return 4f;
                default:
                    if (row.Wrap)
                        return g.MeasureString(row.Left ?? string.Empty, row.Font, (int)width).Height + 2f;
                    return row.Font.GetHeight(g) + 2f;
            }
        }

        private void Text(string left, string right, Font font) =>
            rows.Add(new Row { Kind = RowKind.Text, Left = left, Right = right, Font = font });

        private void Centered(string text, Font font) =>
            rows.Add(new Row { Kind = RowKind.Text, Left = text, Font = font, Center = true });

        private void Separator() => rows.Add(new Row { Kind = RowKind.Separator });

        private void Gap() => rows.Add(new Row { Kind = RowKind.Gap });

        private void DisposeFonts()
        {
            title?.Dispose();
            bold?.Dispose();
            normal?.Dispose();
            title = bold = normal = null;
        }

        public void Dispose()
        {
            DisposeFonts();
            rows.Clear();
        }
    }

    internal sealed class ReceiptPrinterNotFoundException : Exception
    {
        public ReceiptPrinterNotFoundException(string configured, IList<string> installed)
            : base(BuildMessage(configured, installed))
        {
        }

        private static string BuildMessage(string configured, IList<string> installed)
        {
            string text = "No printer is installed on this computer.";
            if (!string.IsNullOrWhiteSpace(configured))
                text = $"The printer \"{configured}\" (ReceiptPrinter in App.config) was not found. " + text;
            return text + " To save receipts as PDF, turn on \"Microsoft Print to PDF\": " +
                   "Start > type \"Turn Windows features on or off\" > tick Microsoft Print to PDF > OK.";
        }
    }
}
