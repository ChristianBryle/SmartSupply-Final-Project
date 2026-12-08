using System;
using System.Collections.Generic;
using PdfSharp;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace SmartSupply
{
    internal sealed class QuotationBuilder : IDocumentBuilder
    {
        private PdfDocument document;
        private PdfPage page;
        private XGraphics gfx;
        private XFont title, bold, normal;
        private double left, right, width, y;

        public void Reset(string documentTitle)
        {
            Dispose();

            document = new PdfDocument();
            document.Info.Title = documentTitle;
            NewPage();

            XPdfFontOptions options = new XPdfFontOptions(PdfFontEncoding.Unicode);
            title = new XFont("Arial", 16, XFontStyle.Bold, options);
            bold = new XFont("Arial", 11, XFontStyle.Bold, options);
            normal = new XFont("Arial", 10, XFontStyle.Regular, options);

            left = 40;
            right = page.Width.Point - 40;
            width = right - left;
        }

        public void BuildHeader(string number, DateTime date, string createdBy)
        {
            gfx.DrawString("SmartSupply", title, XBrushes.Black, new XRect(left, y, width, 20), XStringFormats.TopCenter);
            y += 26;
            gfx.DrawString("Quotation", bold, XBrushes.Black, new XRect(left, y, width, 16), XStringFormats.TopCenter);
            y += 24;

            gfx.DrawString("Quotation No: " + number, normal, XBrushes.Black, left, y);
            y += 16;
            gfx.DrawString("Date: " + date.ToString("yyyy-MM-dd"), normal, XBrushes.Black, left, y);
            y += 16;
            gfx.DrawString("Created By: " + (createdBy ?? "Unknown"), normal, XBrushes.Black, left, y);
            y += 12;

            gfx.DrawLine(XPens.Black, left, y, right, y);
            y += 16;
        }

        public void BuildItems(IEnumerable<DocumentLine> lines)
        {
            double colQty = left + width * 0.45, colPrice = left + width * 0.65;

            gfx.DrawString("Product", bold, XBrushes.Black, left, y);
            gfx.DrawString("Qty", bold, XBrushes.Black, colQty, y);
            gfx.DrawString("Unit Price", bold, XBrushes.Black, colPrice, y);
            DrawRight("Total", bold);
            y += 6;
            gfx.DrawLine(XPens.Black, left, y, right, y);
            y += 14;

            foreach (DocumentLine line in lines)
            {
                if (y > page.Height.Point - 100)
                {
                    gfx.Dispose();
                    NewPage();
                }

                gfx.DrawString(Truncate(line.Product, 40), normal, XBrushes.Black, left, y);
                gfx.DrawString(line.Quantity.ToString(), normal, XBrushes.Black, colQty, y);
                gfx.DrawString(line.UnitPrice.ToString("N2"), normal, XBrushes.Black, colPrice, y);
                DrawRight(line.Amount.ToString("N2"), normal);
                y += 16;
            }
        }

        public void BuildTotals(decimal total)
        {
            gfx.DrawLine(XPens.Black, left, y - 8, right, y - 8);
            y += 8;
            gfx.DrawString("Grand Total:", bold, XBrushes.Black, left, y);
            DrawRight(Money.Peso(total), bold);
            y += 16;
        }

        public void BuildPayment(decimal cashReceived, decimal change)
        {
        }

        public void BuildFooter()
        {
            y += 16;
            gfx.DrawString("Thank you for your interest!", normal, XBrushes.Black, new XRect(left, y, width, 14), XStringFormats.TopCenter);
        }

        public string Save(string filePath)
        {
            gfx.Dispose();
            gfx = null;
            document.Save(filePath);
            Dispose();
            return filePath;
        }

        public void Dispose()
        {
            gfx?.Dispose();
            gfx = null;
            document?.Dispose();
            document = null;
        }

        private void NewPage()
        {
            page = document.AddPage();
            page.Orientation = PageOrientation.Portrait;
            page.Size = PageSize.A4;
            gfx = XGraphics.FromPdfPage(page);
            y = 40;
        }

        private void DrawRight(string text, XFont font)
        {
            double w = gfx.MeasureString(text, font).Width;
            gfx.DrawString(text, font, XBrushes.Black, right - w, y);
        }

        private static string Truncate(string value, int max)
        {
            return value.Length <= max ? value : value.Substring(0, max - 1) + "…";
        }
    }
}
