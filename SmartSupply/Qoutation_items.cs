using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace SmartSupply
{
    public partial class Qoutation_items : Form
    {
        private readonly SalesFacade sales = new SalesFacade();
        private int quotationId;
        private string quotationTitle;

        public Qoutation_items()
        {
            InitializeComponent();
        }

        public Qoutation_items(int quotationId, string quotationTitle) : this()
        {
            this.quotationId = quotationId;
            this.quotationTitle = quotationTitle;
        }

        private void Qoutation_items_Load(object sender, EventArgs e)
        {
            LoadQuotationItems();
            button1.Click += btnExit_Click;
            button2.Click += btnDownloadQuotation_Click;
        }

        private void LoadQuotationItems()
        {
            try
            {
                label1.Text = quotationTitle;

                dataGridView1.DataSource = sales.GetQuotationItems(quotationId);
                dataGridView1.ReadOnly = true;
                dataGridView1.AllowUserToAddRows = false;
                dataGridView1.AllowUserToDeleteRows = false;
                dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                dataGridView1.Columns["Price"].DefaultCellStyle.Format = "N2";
                dataGridView1.Columns["Total"].DefaultCellStyle.Format = "N2";
            }
            catch (SqlException ex)
            {
                ErrorMessages.Show(ex, "load the quotation items", "Quotation Items");
            }
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void btnDownloadQuotation_Click(object sender, EventArgs e)
        {
            try
            {
                string pdfPath = sales.ExportQuotation(quotationId);
                if (pdfPath == null)
                {
                    MessageBox.Show("Quotation not found.", "Download Quotation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                MessageBox.Show($"Quotation saved successfully.\nFile: {pdfPath}", "Download Quotation", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                ErrorMessages.Show(ex, "download the quotation", "Download Quotation");
            }
        }
    }
}
