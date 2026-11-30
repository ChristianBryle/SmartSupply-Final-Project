using System;
using System.Collections.Generic;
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
    public partial class AddProduct : Form
    {
        public AddProduct()
        {
            InitializeComponent();
            ProductFields.Setup(comboBox1, null, numericUpDown2);
            numericUpDown2.Value = 10;

            // Attach emoji validation to product name field
            EmojiValidator.AttachValidation(textBox1, showWarning: true);

            btnSaveProduct.Click += btnSaveProduct_Click;
        }

        private void btnSaveProduct_Click(object sender, EventArgs e)
        {
            if (!ProductFields.Validate(textBox1, comboBox1))
                return;

            try
            {
                DBconnection.Execute(
                    "INSERT INTO products (product_name, category_id, reorder_level) " +
                    "VALUES (@name, @category, @reorder)",
                    new SqlParameter("@name", textBox1.Text.Trim()),
                    new SqlParameter("@category", comboBox1.SelectedValue),
                    new SqlParameter("@reorder", (int)numericUpDown2.Value));

                DialogResult = DialogResult.OK;
                Close();
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Failed to save product.\n" + ex.Message, "Add Product", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
