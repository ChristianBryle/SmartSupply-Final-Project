using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace SmartSupply
{
    public partial class EditProduct : Form
    {
        private readonly int productId;

        public EditProduct()
        {
            InitializeComponent();
        }

        public EditProduct(int productId) : this()
        {
            this.productId = productId;
            ProductFields.Setup(comboBox1, numericUpDown2);

            textBox1.MaxLength = 100;
            EmojiValidator.AttachValidation(textBox1, showWarning: true);

            btnSaveProduct.Click += btnSaveProduct_Click;
            LoadProduct();
        }

        private void LoadProduct()
        {
            DataTable table = DBconnection.Query(
                "SELECT product_name, category_id, reorder_level FROM products WHERE product_id = @id",
                new SqlParameter("@id", productId));
            if (table.Rows.Count == 0)
                return;

            DataRow row = table.Rows[0];
            textBox1.Text = row["product_name"].ToString();
            if (row["category_id"] != DBNull.Value)
                comboBox1.SelectedValue = row["category_id"];
            numericUpDown2.Value = Convert.ToDecimal(row["reorder_level"]);
        }

        private void btnSaveProduct_Click(object sender, EventArgs e)
        {
            if (!ProductFields.Validate(textBox1, comboBox1))
                return;

            try
            {
                if (ProductFields.IsDuplicateName(textBox1, "Edit Product", productId))
                    return;

                DBconnection.Execute(
                    "UPDATE products SET product_name = @name, category_id = @category, " +
                    "reorder_level = @reorder WHERE product_id = @id",
                    new SqlParameter("@name", textBox1.Text.Trim()),
                    new SqlParameter("@category", comboBox1.SelectedValue),
                    new SqlParameter("@reorder", (int)numericUpDown2.Value),
                    new SqlParameter("@id", productId));

                InventoryEvents.Publish(InventoryChange.Products);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (SqlException ex)
            {
                ErrorMessages.Show(ex, "update the product", "Edit Product");
            }
        }
    }
}
