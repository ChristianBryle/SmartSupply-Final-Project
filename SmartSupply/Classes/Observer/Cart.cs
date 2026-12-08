using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace SmartSupply
{
    internal sealed class Cart
    {
        private readonly DataTable table = new DataTable();

        public event EventHandler Changed;

        public Cart()
        {
            table.Columns.Add("ID", typeof(int));
            table.Columns.Add("Product", typeof(string));
            table.Columns.Add("Qty", typeof(int));
            table.Columns.Add("Price", typeof(decimal));
        }

        public DataTable Table => table;

        public bool IsEmpty => table.Rows.Count == 0;

        public decimal Total => table.AsEnumerable().Sum(r => r.Field<decimal>("Price") * r.Field<int>("Qty"));

        public int QuantityOf(int productId)
        {
            DataRow row = Find(productId);
            return row == null ? 0 : row.Field<int>("Qty");
        }

        public void Add(int productId, string productName, int quantity, decimal unitPrice)
        {
            DataRow existing = Find(productId);
            if (existing == null)
                table.Rows.Add(productId, productName, quantity, unitPrice);
            else
                existing["Qty"] = existing.Field<int>("Qty") + quantity;

            Notify();
        }

        public void UpdatePrice(int productId, decimal unitPrice)
        {
            DataRow row = Find(productId);
            if (row != null)
                row["Price"] = unitPrice;
            Notify();
        }

        public void Remove(int productId)
        {
            DataRow row = Find(productId);
            if (row != null)
                table.Rows.Remove(row);
            Notify();
        }

        public void Clear()
        {
            table.Rows.Clear();
            Notify();
        }

        public IEnumerable<(int ProductId, string Product, int Quantity, decimal UnitPrice)> Items()
        {
            foreach (DataRow r in table.Rows)
                yield return (r.Field<int>("ID"), r.Field<string>("Product"), r.Field<int>("Qty"), r.Field<decimal>("Price"));
        }

        public List<DocumentLine> ToDocumentLines()
        {
            return Items().Select(i => new DocumentLine(i.Product, i.Quantity, i.UnitPrice)).ToList();
        }

        private DataRow Find(int productId)
        {
            return table.AsEnumerable().FirstOrDefault(r => r.Field<int>("ID") == productId);
        }

        private void Notify()
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
