using System;
using System.Collections.Generic;

namespace SmartSupply
{
    internal sealed class DocumentLine
    {
        public DocumentLine(string product, int quantity, decimal unitPrice)
        {
            Product = product ?? string.Empty;
            Quantity = quantity;
            UnitPrice = unitPrice;
        }

        public string Product { get; }
        public int Quantity { get; }
        public decimal UnitPrice { get; }
        public decimal Amount => Quantity * UnitPrice;
    }

    internal interface IDocumentBuilder : IDisposable
    {
        void Reset(string documentTitle);
        void BuildHeader(string number, DateTime date, string createdBy);
        void BuildItems(IEnumerable<DocumentLine> lines);
        void BuildTotals(decimal total);
        void BuildPayment(decimal cashReceived, decimal change);
        void BuildFooter();

        string Save(string filePath);
    }
}
