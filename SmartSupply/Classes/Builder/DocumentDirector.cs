using System;
using System.Collections.Generic;
using System.Linq;

namespace SmartSupply
{
    internal sealed class DocumentDirector
    {
        public string MakeReceipt(IDocumentBuilder builder, string saleNumber, DateTime saleDate,
            IList<DocumentLine> lines, decimal cashReceived, decimal change, string filePath)
        {
            decimal total = lines.Sum(l => l.Amount);

            builder.Reset("Receipt " + saleNumber);
            builder.BuildHeader(saleNumber, saleDate, null);
            builder.BuildItems(lines);
            builder.BuildTotals(total);
            builder.BuildPayment(cashReceived, change);
            builder.BuildFooter();
            return builder.Save(filePath);
        }

        public string MakeQuotation(IDocumentBuilder builder, string quotationNumber, DateTime quotationDate,
            string createdBy, IList<DocumentLine> lines, string filePath)
        {
            decimal total = lines.Sum(l => l.Amount);

            builder.Reset("Quotation " + quotationNumber);
            builder.BuildHeader(quotationNumber, quotationDate, createdBy);
            builder.BuildItems(lines);
            builder.BuildTotals(total);
            builder.BuildFooter();
            return builder.Save(filePath);
        }
    }
}
