using System;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace SmartSupply
{
    public partial class Stockin : Form
    {
        private int currentStockAvailable;

        public Stockin(int userId)
        {
            InitializeComponent();
            StockMovement.Setup(comboBox1, numericUpDown1);
            textBox1.MaxLength = 255;
            EmojiValidator.AttachValidation(textBox1, showWarning: true);

            comboBox1.SelectedIndexChanged += (s, e) => ShowStock();
            btnSaveProduct.Click += (s, e) => StockMovement.Save(this, comboBox1, numericUpDown1, textBox1, "Stock In", userId);

            ShowStock();
        }

        private void ShowStock()
        {
            if (comboBox1.SelectedValue == null)
                return;
            try
            {
                currentStockAvailable = StockMovement.GetStock(Convert.ToInt32(comboBox1.SelectedValue));
                label2.Text = currentStockAvailable.ToString();
            }
            catch (SqlException ex)
            {
                ErrorMessages.Show(ex, "load the stock information", "Stock In");
            }
        }
    }
}
