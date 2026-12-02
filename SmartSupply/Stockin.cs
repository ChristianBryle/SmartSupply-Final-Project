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
    public partial class Stockin : Form
    {
        private Label lblStockAvailable;

        private readonly int userId;

        public Stockin() : this(0) { }

        public Stockin(int userId)
        {
            InitializeComponent();
            this.userId = userId;
            StockMovement.Setup(comboBox1, numericUpDown1);

            // Attach emoji validation to remarks field
            EmojiValidator.AttachValidation(textBox1, showWarning: true);

            comboBox1.SelectedIndexChanged += ComboBox1_SelectedIndexChanged;
            btnSaveProduct.Click += (s, e) => StockMovement.Save(this, comboBox1, numericUpDown1, textBox1, "Stock In", userId);

            // Set the stock available label - find it in the form controls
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
                        int stockAvailable = Convert.ToInt32(result.Rows[0]["quantity"]);
                        UpdateStockLabel(stockAvailable);
                    }
                }
                catch (SqlException ex)
                {
                    MessageBox.Show("Failed to retrieve stock information.\n" + ex.Message, "Stock In", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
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

        private void textBox1_TextChanged(object sender, EventArgs e)
        {

        }
    }
}
