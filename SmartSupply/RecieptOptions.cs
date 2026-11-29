using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SmartSupply
{
    public partial class RecieptOptions : Form
    {
        private string receiptPath;
        public string ReceiptAction { get; private set; }

        public RecieptOptions(string saleNumber, decimal change, string receiptFilePath)
        {
            InitializeComponent();
            lblSaleNumber.Text = saleNumber;
            lblChange.Text = "₱ " + change.ToString("N2");
            receiptPath = receiptFilePath;

            btnDownloadAndPrint.Click += BtnDownloadAndPrint_Click;
            btnDownloadOnly.Click += BtnDownloadOnly_Click;
            btnPrintOnly.Click += BtnPrintOnly_Click;
        }

        private void BtnDownloadAndPrint_Click(object sender, EventArgs e)
        {
            ReceiptAction = "DownloadAndPrint";
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void BtnDownloadOnly_Click(object sender, EventArgs e)
        {
            ReceiptAction = "DownloadOnly";
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void BtnPrintOnly_Click(object sender, EventArgs e)
        {
            ReceiptAction = "PrintOnly";
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        public string GetReceiptPath()
        {
            return receiptPath;
        }
    }
}
