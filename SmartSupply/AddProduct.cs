using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace SmartSupply
{
    public partial class AddProduct : Form
    {
        public AddProduct()
        {
            InitializeComponent();
            ProductFields.Setup(comboBox1, numericUpDown2);
            numericUpDown2.Value = 10;

            textBox1.MaxLength = 100;
            EmojiValidator.AttachValidation(textBox1, showWarning: true);

            btnSaveProduct.Click += btnSaveProduct_Click;
        }

        private void btnSaveProduct_Click(object sender, EventArgs e)
        {
            if (!ProductFields.Validate(textBox1, comboBox1))
                return;

            try
            {
                if (ProductFields.IsDuplicateName(textBox1, "Add Product"))
                    return;

                DBconnection.Execute(
                    "INSERT INTO products (product_name, category_id, reorder_level) " +
                    "VALUES (@name, @category, @reorder)",
                    new SqlParameter("@name", textBox1.Text.Trim()),
                    new SqlParameter("@category", comboBox1.SelectedValue),
                    new SqlParameter("@reorder", (int)numericUpDown2.Value));

                InventoryEvents.Publish(InventoryChange.Products);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (SqlException ex)
            {
                ErrorMessages.Show(ex, "save the product", "Add Product");
            }
        }
    }
}
