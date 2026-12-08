using System;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace SmartSupply
{
    internal static class StockMovement
    {
        public static void Setup(ComboBox product, NumericUpDown quantity)
        {
            product.DropDownStyle = ComboBoxStyle.DropDownList;
            product.DisplayMember = "product_name";
            product.ValueMember = "product_id";
            product.DataSource = DBconnection.Query(
                "SELECT product_id, product_name FROM products WHERE is_active = 1 ORDER BY product_name");
            quantity.Minimum = 1;
            quantity.Maximum = 1000000;
        }

        public static int GetStock(int productId)
        {
            return Convert.ToInt32(DBconnection.Scalar(
                "SELECT quantity FROM products WHERE product_id = @id",
                new SqlParameter("@id", productId)) ?? 0);
        }

        public static bool Record(int productId, string typeName, int quantity, string remarks, int userId)
        {
            bool recorded;
            using (var conn = DBconnection.GetConnection())
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    recorded = Apply(conn, tx, productId, typeName, quantity, remarks, userId, null);
                    if (recorded)
                        tx.Commit();
                    else
                        tx.Rollback();
                }
            }

            if (recorded)
                InventoryEvents.Publish(InventoryChange.Stock);
            return recorded;
        }

        internal static bool Apply(SqlConnection conn, SqlTransaction tx, int productId, string typeName,
            int quantity, string remarks, int userId, int? saleId)
        {
            int typeId, direction;
            using (var find = new SqlCommand(
                "SELECT type_id, direction FROM movement_types WHERE type_name = @name", conn, tx))
            {
                find.Parameters.AddWithValue("@name", typeName);
                using (var reader = find.ExecuteReader())
                {
                    if (!reader.Read())
                        throw new InvalidOperationException("Movement type '" + typeName + "' is missing from movement_types.");
                    typeId = reader.GetInt32(0);
                    direction = reader.GetInt16(1);
                }
            }

            int delta = quantity * direction;

            using (var update = new SqlCommand(
                "UPDATE products SET quantity = quantity + @delta " +
                "WHERE product_id = @id AND quantity + @delta >= 0", conn, tx))
            {
                update.Parameters.AddWithValue("@delta", delta);
                update.Parameters.AddWithValue("@id", productId);
                if (update.ExecuteNonQuery() == 0)
                    return false;
            }

            using (var log = new SqlCommand(
                "INSERT INTO inventory_movements (product_id, type_id, quantity, sale_id, created_by, remarks) " +
                "VALUES (@id, @type, @quantity, @sale, @user, @remarks)", conn, tx))
            {
                log.Parameters.AddWithValue("@id", productId);
                log.Parameters.AddWithValue("@type", typeId);
                log.Parameters.AddWithValue("@quantity", quantity);
                log.Parameters.AddWithValue("@sale", saleId.HasValue ? (object)saleId.Value : DBNull.Value);
                log.Parameters.AddWithValue("@user", userId);
                log.Parameters.AddWithValue("@remarks", string.IsNullOrWhiteSpace(remarks) ? (object)DBNull.Value : remarks.Trim());
                log.ExecuteNonQuery();
            }

            return true;
        }

        public static bool Save(Form form, ComboBox product, NumericUpDown quantity, TextBox remarks, string type, int userId)
        {
            if (product.SelectedValue == null)
            {
                MessageBox.Show("Please select a product.", type, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            try
            {
                if (!Record(Convert.ToInt32(product.SelectedValue), type, (int)quantity.Value, remarks.Text, userId))
                {
                    MessageBox.Show("Insufficient stock for this product.", type, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                ErrorMessages.Show(ex, "record the movement", type);
                return false;
            }

            form.DialogResult = DialogResult.OK;
            form.Close();
            return true;
        }
    }
}
