using System;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SmartSupply
{
    public partial class StockOut : Form
    {
        private Label lblStockAvailable;
        private int currentStockAvailable = 0;

        private readonly int userId;

        public StockOut() : this(0) { }

        public StockOut(int userId)
        {
            InitializeComponent();
            this.userId = userId;
            StockMovement.Setup(comboBox1, numericUpDown1);

            // Attach emoji validation to remarks field
            EmojiValidator.AttachValidation(textBox1, showWarning: true);

            comboBox1.SelectedIndexChanged += ComboBox1_SelectedIndexChanged;
            numericUpDown1.ValueChanged += NumericUpDown1_ValueChanged;
            btnSaveProduct.Click += (s, e) => HandleStockOutSave();

            foreach (Control control in this.Controls)
            {
                if (control is Label label && label.Name.Contains("lblStockAvailable") || label2.Text.Contains("    "))
                {
                    SetStockAvailableLabel(label2);
                    break;
                }
            }
        }

        private void ComboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboBox1.SelectedValue != null)
            {
                try
                {
                    int productId = Convert.ToInt32(comboBox1.SelectedValue);
                    DataTable result = DBconnection.Query(
                        "SELECT quantity FROM products WHERE product_id = @id",
                        new SqlParameter("@id", productId));

                    if (result.Rows.Count > 0)
                    {
                        currentStockAvailable = Convert.ToInt32(result.Rows[0]["quantity"]);
                        UpdateStockLabel(currentStockAvailable);
                        numericUpDown1.Value = 1;
                    }
                }
                catch (SqlException ex)
                {
                    MessageBox.Show("Failed to retrieve stock information.\n" + ex.Message, "Stock Out", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void NumericUpDown1_ValueChanged(object sender, EventArgs e)
        {
            if (numericUpDown1.Value > currentStockAvailable)
            {
                numericUpDown1.Value = currentStockAvailable;
            }
        }

        private void HandleStockOutSave()
        {
            if (comboBox1.SelectedValue == null)
            {
                MessageBox.Show("Please select a product.", "Stock Out", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (numericUpDown1.Value > currentStockAvailable)
            {
                MessageBox.Show($"Insufficient stock. Available: {currentStockAvailable}, Requested: {numericUpDown1.Value}", "Stock Out", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            StockMovement.Save(this, comboBox1, numericUpDown1, textBox1, "Stock Out", userId);
        }

        private void UpdateStockLabel(int stock)
        {
            if (lblStockAvailable != null)
            {
                lblStockAvailable.Text = stock.ToString();
            }
        }

        public void SetStockAvailableLabel(Label label)
        {
            lblStockAvailable = label;
        }
    }
}
