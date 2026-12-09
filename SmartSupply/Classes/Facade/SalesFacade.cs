using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;

namespace SmartSupply
{
    internal sealed class SaleResult
    {
        public int SaleId { get; set; }
        public string SaleNumber { get; set; }
        public DateTime SaleDate { get; set; }
        public decimal CashReceived { get; set; }
        public decimal Change { get; set; }

        public string ReceiptPath { get; set; }

        public List<DocumentLine> Lines { get; set; }

        public Exception ReceiptError { get; set; }
    }

    internal sealed class InsufficientStockException : Exception
    {
        public InsufficientStockException(string productName)
            : base("Not enough stock for " + productName + ".")
        {
            ProductName = productName;
        }

        public string ProductName { get; }
    }

    internal sealed class SalesFacade
    {
        private readonly DocumentDirector director = new DocumentDirector();

        public SaleResult CompleteSale(Cart cart, decimal cashReceived, int userId)
        {
            if (cart == null || cart.IsEmpty)
                throw new InvalidOperationException("The cart is empty.");

            decimal total = cart.Total;
            if (cashReceived < total)
                throw new ArgumentException("Cash received must be at least the total.", nameof(cashReceived));

            var items = cart.Items().ToList();
            List<DocumentLine> lines = cart.ToDocumentLines();
            var result = new SaleResult { CashReceived = cashReceived, Change = cashReceived - total, Lines = lines };

            using (SqlConnection conn = DBconnection.Open())
            using (SqlTransaction tx = conn.BeginTransaction())
            {
                VerifyCart(conn, tx, items);

                using (var cmd = new SqlCommand(
                    "INSERT INTO sales (cash_received, created_by) VALUES (@cash, @user); " +
                    "SELECT CAST(SCOPE_IDENTITY() AS INT);", conn, tx))
                {
                    cmd.Parameters.AddWithValue("@cash", cashReceived);
                    cmd.Parameters.AddWithValue("@user", userId);
                    result.SaleId = (int)cmd.ExecuteScalar();
                }

                using (var cmd = new SqlCommand("SELECT sale_number, sale_date FROM sales WHERE sale_id = @id", conn, tx))
                {
                    cmd.Parameters.AddWithValue("@id", result.SaleId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        reader.Read();
                        result.SaleNumber = reader.GetString(0);
                        result.SaleDate = reader.GetDateTime(1);
                    }
                }

                foreach (var item in items)
                {
                    if (!StockMovement.Apply(conn, tx, item.ProductId, "Sale", item.Quantity, null, userId, result.SaleId))
                    {
                        tx.Rollback();
                        throw new InsufficientStockException(item.Product);
                    }

                    using (var cmd = new SqlCommand(
                        "INSERT INTO sale_items (sale_id, product_id, quantity, unit_price) VALUES (@sid, @pid, @qty, @price)", conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@sid", result.SaleId);
                        cmd.Parameters.AddWithValue("@pid", item.ProductId);
                        cmd.Parameters.AddWithValue("@qty", item.Quantity);
                        cmd.Parameters.AddWithValue("@price", item.UnitPrice);
                        cmd.ExecuteNonQuery();
                    }
                }

                tx.Commit();
            }

            InventoryEvents.Publish(InventoryChange.Sale);

            try
            {
                string path = ReceiptFileName(result);
                using (var builder = new ReceiptBuilder())
                {
                    result.ReceiptPath = director.MakeReceipt(builder, result.SaleNumber, result.SaleDate,
                        lines, result.CashReceived, result.Change, path);
                }

                DBconnection.Execute("UPDATE sales SET receipt_path = @path WHERE sale_id = @id",
                    new SqlParameter("@path", result.ReceiptPath), new SqlParameter("@id", result.SaleId));
            }
            catch (Exception ex)
            {
                result.ReceiptError = ex;
            }

            return result;
        }

        private static void VerifyCart(SqlConnection conn, SqlTransaction tx,
            List<(int ProductId, string Product, int Quantity, decimal UnitPrice)> items)
        {
            var changes = new List<CartChange>();

            foreach (var item in items)
            {
                using (var cmd = new SqlCommand(
                    "SELECT unit_price, is_active FROM products WITH (UPDLOCK, ROWLOCK) WHERE product_id = @id", conn, tx))
                {
                    cmd.Parameters.AddWithValue("@id", item.ProductId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        bool exists = reader.Read();
                        if (!exists || !reader.GetBoolean(1))
                        {
                            changes.Add(new CartChange { ProductId = item.ProductId, Product = item.Product, OldPrice = item.UnitPrice, NewPrice = null });
                        }
                        else if (reader.GetDecimal(0) != item.UnitPrice)
                        {
                            changes.Add(new CartChange { ProductId = item.ProductId, Product = item.Product, OldPrice = item.UnitPrice, NewPrice = reader.GetDecimal(0) });
                        }
                    }
                }
            }

            if (changes.Count > 0)
                throw new CartChangedException(changes);
        }

        /// <summary>
        /// Prints the receipt directly to the printer set in App.config (ReceiptPrinter),
        /// or the Windows default printer when that setting is empty.
        /// Opens the Windows Print window first; returns the printer used, or null if cancelled.
        /// </summary>
        public string PrintReceipt(SaleResult sale, System.Windows.Forms.IWin32Window owner = null)
        {
            if (sale == null)
                throw new ArgumentNullException(nameof(sale));

            string printerName = ConfigurationManager.AppSettings["ReceiptPrinter"];
            using (var builder = new ReceiptPrintBuilder())
            {
                // Used only when the printer is a print-to-PDF printer: saves into the
                // ReceiptFolder with the usual receipt name instead of asking with Save As.
                builder.PrintFileName = sale.ReceiptPath ?? ReceiptFileName(sale);
                builder.ShowPrintDialog = true;
                builder.Owner = owner;

                string printer = director.MakeReceipt(builder, sale.SaleNumber, sale.SaleDate,
                    sale.Lines ?? new List<DocumentLine>(), sale.CashReceived, sale.Change, printerName);

                if (builder.SavedFile != null)
                    sale.ReceiptPath = builder.SavedFile;
                return printer;
            }
        }

        /// <summary>Default receipt file: ReceiptFolder\OR-000001_yyyyMMdd_HHmmss.pdf</summary>
        private static string ReceiptFileName(SaleResult sale) =>
            Path.Combine(DocumentFolders.Receipts, $"{sale.SaleNumber}_{sale.SaleDate:yyyyMMdd_HHmmss}.pdf");

        public string SaveQuotation(Cart cart, int userId)
        {
            if (cart == null || cart.IsEmpty)
                throw new InvalidOperationException("The cart is empty.");

            var items = cart.Items().ToList();
            string quotationNumber;
            using (SqlConnection conn = DBconnection.Open())
            using (SqlTransaction tx = conn.BeginTransaction())
            {
                VerifyCart(conn, tx, items);

                int quotationId;
                using (var cmd = new SqlCommand(
                    "INSERT INTO quotations (created_by) VALUES (@user); SELECT CAST(SCOPE_IDENTITY() AS INT);", conn, tx))
                {
                    cmd.Parameters.AddWithValue("@user", userId);
                    quotationId = (int)cmd.ExecuteScalar();
                }

                using (var cmd = new SqlCommand("SELECT quotation_number FROM quotations WHERE quotation_id = @id", conn, tx))
                {
                    cmd.Parameters.AddWithValue("@id", quotationId);
                    quotationNumber = (string)cmd.ExecuteScalar();
                }

                foreach (var item in items)
                {
                    using (var cmd = new SqlCommand(
                        "INSERT INTO quotation_items (quotation_id, product_id, quantity, unit_price) " +
                        "VALUES (@qid, @pid, @qty, @price)", conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@qid", quotationId);
                        cmd.Parameters.AddWithValue("@pid", item.ProductId);
                        cmd.Parameters.AddWithValue("@qty", item.Quantity);
                        cmd.Parameters.AddWithValue("@price", item.UnitPrice);
                        cmd.ExecuteNonQuery();
                    }
                }

                tx.Commit();
            }

            InventoryEvents.Publish(InventoryChange.Quotations);
            return quotationNumber;
        }

        public void DeleteQuotation(int quotationId)
        {
            DBconnection.Execute(
                "DELETE FROM quotation_items WHERE quotation_id = @id; DELETE FROM quotations WHERE quotation_id = @id;",
                new SqlParameter("@id", quotationId));
            InventoryEvents.Publish(InventoryChange.Quotations);
        }

        public DataTable GetQuotationItems(int quotationId)
        {
            return DBconnection.Query(
                "SELECT p.product_name AS [Product], i.quantity AS [Qty], i.unit_price AS [Price], (i.quantity * i.unit_price) AS [Total] " +
                "FROM quotation_items i JOIN products p ON p.product_id = i.product_id " +
                "WHERE i.quotation_id = @id ORDER BY p.product_name",
                new SqlParameter("@id", quotationId));
        }

        public string ExportQuotation(int quotationId)
        {
            DataTable header = DBconnection.Query(
                "SELECT q.quotation_number, q.quotation_date, u.username " +
                "FROM quotations q LEFT JOIN admins u ON u.user_id = q.created_by " +
                "WHERE q.quotation_id = @id",
                new SqlParameter("@id", quotationId));
            if (header.Rows.Count == 0)
                return null;

            DataRow h = header.Rows[0];
            string number = h["quotation_number"].ToString();
            DateTime date = Convert.ToDateTime(h["quotation_date"]);
            string createdBy = h["username"] != DBNull.Value ? h["username"].ToString() : "Unknown";

            List<DocumentLine> lines = GetQuotationItems(quotationId)
                .AsEnumerable()
                .Select(r => new DocumentLine(r.Field<string>("Product"), r.Field<int>("Qty"), r.Field<decimal>("Price")))
                .ToList();

            string path = Path.Combine(DocumentFolders.Quotations, number + ".pdf");
            using (var builder = new QuotationBuilder())
            {
                return director.MakeQuotation(builder, number, date, createdBy, lines, path);
            }
        }
    }
}
