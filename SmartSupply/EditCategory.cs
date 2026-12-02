using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace SmartSupply
{
    public partial class EditCategory : Form
    {
        private readonly int categoryId;
        private string originalName = string.Empty;

        public EditCategory()
        {
            InitializeComponent();
        }

        public EditCategory(int categoryId) : this()
        {
            this.categoryId = categoryId;

            Text = "Edit Category";
            StartPosition = FormStartPosition.CenterParent;
            AcceptButton = btnSaveProduct;
            textBox1.MaxLength = 100;  

            EmojiValidator.AttachValidation(textBox1, showWarning: true);
            Load += (s, e) => LoadCategory();
        }

        private void LoadCategory()
        {
            try
            {
                DataTable table = DBconnection.Query(
                    "SELECT category_name FROM categories WHERE category_id = @id",
                    new SqlParameter("@id", categoryId));

                if (table.Rows.Count == 0)
                {
                    MessageBox.Show("This category no longer exists.", "Edit Category", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    DialogResult = DialogResult.Cancel;
                    Close();
                    return;
                }

                originalName = table.Rows[0]["category_name"].ToString();
                textBox1.Text = originalName;
                textBox1.SelectAll();
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Failed to load category.\n" + ex.Message, "Edit Category", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnSaveProduct_Click(object sender, EventArgs e)
        {
            string name = textBox1.Text.Trim();

            if (name.Length == 0)
            {
                MessageBox.Show("Please enter a category name.", "Edit Category", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox1.Focus();
                return;
            }

            if (EmojiValidator.ContainsEmoji(name))
            {
                MessageBox.Show("Category name cannot contain emojis or special characters.", "Edit Category", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox1.Focus();
                return;
            }

            if (name == originalName)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }

            try
            {
                object exists = DBconnection.Scalar(
                    "SELECT COUNT(*) FROM categories WHERE category_name = @name AND category_id <> @id",
                    new SqlParameter("@name", name),
                    new SqlParameter("@id", categoryId));

                if (Convert.ToInt32(exists) > 0)
                {
                    MessageBox.Show("Another category already has this name.", "Edit Category", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    textBox1.Focus();
                    return;
                }

                DBconnection.Execute(
                    "UPDATE categories SET category_name = @name WHERE category_id = @id",
                    new SqlParameter("@name", name),
                    new SqlParameter("@id", categoryId));

                DialogResult = DialogResult.OK;
                Close();
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Failed to update category.\n" + ex.Message, "Edit Category", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}