using System;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace SmartSupply
{
    internal static class ProductFields
    {
        public static void Setup(ComboBox category, NumericUpDown reorder)
        {
            category.DropDownStyle = ComboBoxStyle.DropDownList;
            category.DisplayMember = "category_name";
            category.ValueMember = "category_id";
            category.DataSource = DBconnection.Query("SELECT category_id, category_name FROM categories ORDER BY category_name");

            reorder.Maximum = 1000000;
        }

        public static bool Validate(TextBox name, ComboBox category)
        {
            if (name.Text.Trim().Length == 0)
            {
                MessageBox.Show("Product name is required.", "Product", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            if (category.SelectedValue == null)
            {
                MessageBox.Show("Please select a category. Add one in the Categories page first.", "Product", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            return true;
        }

        // Returns true (and warns the user) if another active product already uses this name.
        // Pass the product's own id when editing so it isn't counted as its own duplicate.
        public static bool IsDuplicateName(TextBox name, string title, int excludeProductId = 0)
        {
            object exists = DBconnection.Scalar(
                "SELECT COUNT(*) FROM products WHERE product_name = @name AND is_active = 1 AND product_id <> @id",
                new SqlParameter("@name", name.Text.Trim()),
                new SqlParameter("@id", excludeProductId));

            if (Convert.ToInt32(exists) > 0)
            {
                MessageBox.Show("Product already exists.", title, MessageBoxButtons.OK, MessageBoxIcon.Information);
                name.Focus();
                return true;
            }
            return false;
        }
    }
}
