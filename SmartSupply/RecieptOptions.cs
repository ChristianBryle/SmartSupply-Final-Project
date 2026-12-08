using System;
using System.Windows.Forms;

namespace SmartSupply
{
    public enum ReceiptAction
    {
        DownloadOnly,
        PrintOnly
    }

    public partial class RecieptOptions : Form
    {
        public ReceiptAction ReceiptAction { get; private set; }

        public RecieptOptions(string saleNumber, decimal change)
        {
            InitializeComponent();
            lblSaleNumber.Text = saleNumber;
            lblChange.Text = Money.Peso(change);

            btnDownloadOnly.Click += (s, e) => Choose(ReceiptAction.DownloadOnly);
            btnPrintOnly.Click += (s, e) => Choose(ReceiptAction.PrintOnly);
        }

        private void Choose(ReceiptAction action)
        {
            ReceiptAction = action;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
