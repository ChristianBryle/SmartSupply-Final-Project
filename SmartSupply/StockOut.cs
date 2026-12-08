using System;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace SmartSupply
{
    public partial class StockOut : Form
    {
        private int currentStockAvailable;

        public StockOut(int userId)
        {
            InitializeComponent();
            StockMovement.Setup(comboBox1, numericUpDown1);
            textBox1.MaxLength = 255;
            EmojiValidator.AttachValidation(textBox1, showWarning: true);

            comboBox1.SelectedIndexChanged += (s, e) => ShowStock();
            btnSaveProduct.Click += (s, e) =>
            {
                if (numericUpDown1.Value > currentStockAvailable)
                {
                    MessageBox.Show($"Insufficient stock. Available: {currentStockAvailable}, Requested: {numericUpDown1.Value}", "Stock Out", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                StockMovement.Save(this, comboBox1, numericUpDown1, textBox1, "Stock Out", userId);
            };

            ShowStock();
        }

        private void ShowStock()
        {
            if (comboBox1.SelectedValue == null)
                return;
            try
            {
                currentStockAvailable = StockMovement.GetStock(Convert.ToInt32(comboBox1.SelectedValue));

                numericUpDown1.Maximum = Math.Max(1, currentStockAvailable);
                numericUpDown1.Value = 1;
                label2.Text = currentStockAvailable.ToString();
            }
            catch (SqlException ex)
            {
                ErrorMessages.Show(ex, "load the stock information", "Stock Out");
            }
        }
    }
}
