using System;
using System.Collections.Generic;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace SmartSupply
{
    internal sealed class ReceiptBuilder : IDocumentBuilder
    {
        private const string Separator = "===================================================";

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
            page = document.AddPage();
            page.Width = XUnit.FromMillimeter(80);
            page.Height = XUnit.FromMillimeter(200);

            XPdfFontOptions options = new XPdfFontOptions(PdfFontEncoding.Unicode);
            title = new XFont("Courier New", 10, XFontStyle.Bold, options);
            bold = new XFont("Courier New", 8, XFontStyle.Bold, options);
            normal = new XFont("Courier New", 7, XFontStyle.Regular, options);

            gfx = XGraphics.FromPdfPage(page);
            left = 5;
            right = page.Width.Point - 5;
            width = right - left;
            y = 8;
        }

        public void BuildHeader(string number, DateTime date, string createdBy)
        {
            Line(normal, 8);
            gfx.DrawString("SMARTSUPPLY", title, XBrushes.Black, new XRect(left, y, width, 10), XStringFormats.TopCenter);
            y += 10;
            gfx.DrawString("SALES RECEIPT", bold, XBrushes.Black, new XRect(left, y, width, 8), XStringFormats.TopCenter);
            y += 18;
            Line(normal, 10);

            gfx.DrawString($"Receipt no. : {number}", normal, XBrushes.Black, left, y);
            y += 7;
            gfx.DrawString($"Date        : {date:yyyy-MM-dd HH:mm}", normal, XBrushes.Black, left, y);
            y += 7;
            Line(normal, 10);
        }

        public void BuildItems(IEnumerable<DocumentLine> lines)
        {
            foreach (DocumentLine line in lines)
            {
                if (y > page.Height.Point - 50)
                {
                    page.Height = XUnit.FromMillimeter(page.Height.Millimeter + 100);
                    gfx.Dispose();
                    gfx = XGraphics.FromPdfPage(page);
                }

                gfx.DrawString(line.Product.ToUpper(), bold, XBrushes.Black, left, y);
                y += 7;
                gfx.DrawString($"{line.Quantity} x {line.UnitPrice:N2}", normal, XBrushes.Black, left, y);
                DrawRight(line.Amount.ToString("N2"), normal);
                y += 8;
            }
        }

        public void BuildTotals(decimal total)
        {
            Line(normal, 7);
            gfx.DrawString("Subtotal", normal, XBrushes.Black, left, y);
            DrawRight(total.ToString("N2"), normal);
            y += 7;
            Line(normal, 7);

            gfx.DrawString("TOTAL AMOUNT", bold, XBrushes.Black, left, y);
            DrawRight(Money.Peso(total), bold);
            y += 8;
        }

        public void BuildPayment(decimal cashReceived, decimal change)
        {
            gfx.DrawString("Cash Received", normal, XBrushes.Black, left, y);
            DrawRight(Money.Peso(cashReceived), normal);
            y += 7;

            gfx.DrawString("Change", normal, XBrushes.Black, left, y);
            DrawRight(Money.Peso(change), normal);
            y += 8;
        }

        public void BuildFooter()
        {
            Line(normal, 8);
            gfx.DrawString("Thank you for your purchase!", normal, XBrushes.Black, new XRect(left, y, width, 8), XStringFormats.TopCenter);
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

        private void Line(XFont font, double advance)
        {
            gfx.DrawString(Separator, font, XBrushes.Black, left, y);
            y += advance;
        }

        private void DrawRight(string text, XFont font)
        {
            double w = gfx.MeasureString(text, font).Width;
            gfx.DrawString(text, font, XBrushes.Black, right - w, y);
        }
    }
}
