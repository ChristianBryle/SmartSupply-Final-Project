using System;
using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;

namespace SmartSupply
{
    /// <summary>
    /// SmartSupply's own Print window: shows a preview of the receipt and lets the cashier choose
    /// the printer and number of copies. Used instead of the Windows 11 Print window, which
    /// can't show previews for desktop programs.
    /// </summary>
    internal sealed class ReceiptPrintPreview : Form
    {
        private readonly PrintDocument document;
        private readonly ComboBox cboPrinter = new ComboBox();
        private readonly NumericUpDown numCopies = new NumericUpDown();
        private readonly Label lblSaveNote = new Label();
        private readonly PrintPreviewControl preview = new PrintPreviewControl();
        private readonly string saveFile;

        public ReceiptPrintPreview(PrintDocument document, string saveFile)
        {
            this.document = document;
            this.saveFile = saveFile;

            Text = "Print Receipt";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(760, 600);
            Font = new Font("Segoe UI", 10f);
            BackColor = Color.White;

            var lblPrinter = new Label { Text = "Printer", Location = new Point(16, 16), AutoSize = true };
            cboPrinter.DropDownStyle = ComboBoxStyle.DropDownList;
            cboPrinter.Location = new Point(16, 42);
            cboPrinter.Width = 260;
            foreach (string name in PrinterSettings.InstalledPrinters)
                cboPrinter.Items.Add(name);
            cboPrinter.SelectedItem = document.PrinterSettings.PrinterName;
            if (cboPrinter.SelectedIndex < 0 && cboPrinter.Items.Count > 0)
                cboPrinter.SelectedIndex = 0;
            cboPrinter.SelectedIndexChanged += (s, e) => PrinterChanged();

            var lblCopies = new Label { Text = "Copies", Location = new Point(16, 86), AutoSize = true };
            numCopies.Location = new Point(16, 112);
            numCopies.Width = 80;
            numCopies.Minimum = 1;
            numCopies.Maximum = 20;
            numCopies.Value = 1;

            lblSaveNote.Location = new Point(16, 156);
            lblSaveNote.Size = new Size(260, 120);
            lblSaveNote.ForeColor = Color.DimGray;

            var btnPrint = new Button
            {
                Text = "Print",
                Location = new Point(16, 540),
                Size = new Size(125, 40),
                BackColor = Color.White,
                FlatStyle = FlatStyle.Popup,
                DialogResult = DialogResult.OK
            };
            var btnCancel = new Button
            {
                Text = "Cancel",
                Location = new Point(151, 540),
                Size = new Size(125, 40),
                BackColor = Color.White,
                FlatStyle = FlatStyle.Popup,
                DialogResult = DialogResult.Cancel
            };
            AcceptButton = btnPrint;
            CancelButton = btnCancel;

            preview.Location = new Point(292, 16);
            preview.Size = new Size(452, 568);
            preview.AutoZoom = false;
            preview.Zoom = 1.0;
            preview.UseAntiAlias = true;
            preview.BackColor = Color.Gainsboro;
            preview.Document = document;

            Controls.AddRange(new Control[] { lblPrinter, cboPrinter, lblCopies, numCopies, lblSaveNote, btnPrint, btnCancel, preview });
            PrinterChanged();
        }

        public string SelectedPrinter => cboPrinter.SelectedItem as string;

        public short Copies => (short)numCopies.Value;

        private void PrinterChanged()
        {
            if (SelectedPrinter != null)
            {
                document.PrinterSettings.PrinterName = SelectedPrinter;
                preview.InvalidatePreview();
            }

            bool pdf = ReceiptPrintBuilder.IsPdfPrinter(SelectedPrinter);
            numCopies.Enabled = !pdf;
            if (pdf)
                numCopies.Value = 1;

            lblSaveNote.Text = pdf
                ? "The PDF will be saved automatically to:\n" + saveFile
                : "The receipt will print on this printer.\nA PDF copy is also saved to the receipt folder.";
        }
    }
}
