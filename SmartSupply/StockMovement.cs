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

        /// <summary>
        /// Records one movement and updates the product's stock in a single transaction.
        /// typeName must exist in movement_types ('Stock In', 'Stock Out', 'Sale').
        /// The stock goes up or down based on that type's direction (+1 / -1).
        /// Returns false if the movement would make the stock negative.
        /// </summary>
        public static bool Record(int productId, string typeName, int quantity, string remarks, int userId)
        {
            using (var conn = DBconnection.GetConnection())
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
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
                        {
                            tx.Rollback();
                            return false;
                        }
                    }

                    using (var log = new SqlCommand(
                        "INSERT INTO inventory_movements (product_id, type_id, quantity, created_by, remarks) " +
                        "VALUES (@id, @type, @quantity, @user, @remarks)", conn, tx))
                    {
                        log.Parameters.AddWithValue("@id", productId);
                        log.Parameters.AddWithValue("@type", typeId);
                        log.Parameters.AddWithValue("@quantity", quantity);
                        log.Parameters.AddWithValue("@user", userId);
                        log.Parameters.AddWithValue("@remarks", string.IsNullOrWhiteSpace(remarks) ? (object)DBNull.Value : remarks.Trim());
                        log.ExecuteNonQuery();
                    }

                    tx.Commit();
                    return true;
                }
            }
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
                MessageBox.Show("Failed to record movement.\n" + ex.Message, type, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            form.DialogResult = DialogResult.OK;
            form.Close();
            return true;
        }
    }
}
