using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using PosStockApi.DTOs;

namespace PosStockApi.Services;

public interface IPdfReportService
{
    byte[] GeneratePdf(StockReportResponse report);
}

public class PdfReportService : IPdfReportService
{
    public byte[] GeneratePdf(StockReportResponse report)
    {
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(1.5f, Unit.Centimetre);
                page.DefaultTextStyle(x => x.FontSize(9).FontFamily("Arial"));

                // ── Header ───────────────────────────────────────────────────
                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text(report.Company.Name)
                                .FontSize(16).Bold().FontColor("#1a3a2a");
                            c.Item().Text("Stock Report")
                                .FontSize(11).FontColor("#5c5a54");
                        });
                        row.ConstantItem(200).Column(c =>
                        {
                            c.Item().AlignRight().Text($"Generated: {report.GeneratedAt}")
                                .FontSize(8).FontColor("#9c9a94");
                            c.Item().AlignRight().Text($"Source: {report.FileName}")
                                .FontSize(8).FontColor("#9c9a94");
                        });
                    });

                    col.Item().PaddingTop(6).LineHorizontal(1).LineColor("#1a3a2a");
                    col.Item().PaddingBottom(4);

                    col.Item().Background("#f5f4f0").Padding(8).Row(row =>
                    {
                        SummaryCell(row, "Products", report.Summary.TotalProducts.ToString());
                        SummaryCell(row, "Stock Value", $"LKR {report.Summary.TotalStockValue:N0}");
                        SummaryCell(row, "Revenue", $"LKR {report.Summary.TotalRevenue:N0}");
                        SummaryCell(row, "Gross Profit", $"LKR {report.Summary.TotalGrossProfit:N0}");
                        SummaryCell(row, "Margin", $"{report.Summary.OverallMarginPercent:N1}%");
                        SummaryCell(row, "Alerts", $"{report.Summary.OutOfStockCount + report.Summary.NegativeStockCount}");
                    });
                });

                // ── Content ───────────────────────────────────────────────────
                page.Content().PaddingTop(12).Column(col =>
                {
                    col.Item().Text("Inventory Stock")
                        .FontSize(11).Bold().FontColor("#1a3a2a");

                    col.Item().PaddingTop(4).Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.ConstantColumn(35);   // Code
                            cols.RelativeColumn(3);    // Name
                            cols.ConstantColumn(35);   // Unit
                            cols.ConstantColumn(60);   // Cost
                            cols.ConstantColumn(60);   // Price
                            cols.ConstantColumn(45);   // Markup
                            cols.ConstantColumn(50);   // Qty
                            cols.ConstantColumn(65);   // Stock Val
                            cols.ConstantColumn(50);   // Sold
                            cols.ConstantColumn(65);   // Revenue
                            cols.ConstantColumn(65);   // Profit
                            cols.ConstantColumn(45);   // Margin
                            cols.ConstantColumn(55);   // Status
                        });

                        // FIX: call table.Header() ONCE — add all cells inside one call
                        table.Header(header =>
                        {
                            string[] cols = { "Code", "Product", "Unit", "Cost", "Price", "Markup%", "Qty", "Stock Val", "Sold", "Revenue", "Profit", "Margin%", "Status" };
                            foreach (var col in cols)
                            {
                                header.Cell()
                                    .Background("#1a3a2a")
                                    .Padding(4)
                                    .Text(col)
                                    .FontSize(8)
                                    .Bold()
                                    .FontColor(Colors.White);
                            }
                        });

                        // Data rows
                        foreach (var item in report.StockItems)
                        {
                            string bg = item.StockStatus == "negative" ? "#fdf0ee"
                                      : item.StockStatus == "out" ? "#fef5ee"
                                      : "#ffffff";

                            string qtyColor = item.StockStatus == "negative" ? "#c0392b"
                                            : item.StockStatus == "out" ? "#d4691e"
                                            : "#1a3a2a";

                            string profitColor = item.GrossProfit > 0 ? "#1a6b3a" : "#c0392b";
                            string statusColor = item.StockStatus == "negative" ? "#c0392b"
                                               : item.StockStatus == "out" ? "#d4691e"
                                               : "#1a6b3a";

                            TableCell(table, item.Code, bg);
                            TableCellBold(table, item.Name, bg);
                            TableCell(table, item.Unit ?? "—", bg);
                            TableCellRight(table, $"{item.Cost:N0}", bg);
                            TableCellRight(table, $"{item.Price:N0}", bg);
                            TableCellRight(table, $"{item.Markup:N1}%", bg);
                            TableCellRight(table, $"{item.Quantity:N0}", bg, qtyColor);
                            TableCellRight(table, $"{Math.Abs(item.StockValue):N0}", bg);
                            TableCellRight(table, $"{item.TotalSold:N0}", bg);
                            TableCellRight(table, $"{item.Revenue:N0}", bg);
                            TableCellRight(table, $"{item.GrossProfit:N0}", bg, profitColor);
                            TableCellRight(table, $"{item.MarginPercent:N1}%", bg);
                            TableCell(table, item.StockStatus.ToUpper(), bg, statusColor);
                        }
                    });

                    // Void records table
                    if (report.VoidRecords.Any())
                    {
                        col.Item().PaddingTop(16).Text("Void Records")
                            .FontSize(11).Bold().FontColor("#c0392b");

                        col.Item().PaddingTop(4).Table(table =>
                        {
                            table.ColumnsDefinition(cols =>
                            {
                                cols.ConstantColumn(50);
                                cols.RelativeColumn(3);
                                cols.ConstantColumn(40);
                                cols.ConstantColumn(70);
                                cols.ConstantColumn(70);
                                cols.ConstantColumn(60);
                                cols.ConstantColumn(80);
                            });

                            // FIX: single Header() call for voids table too
                            table.Header(header =>
                            {
                                string[] cols = { "Order #", "Product", "Qty", "Price", "Total", "Status", "Date" };
                                foreach (var col in cols)
                                {
                                    header.Cell()
                                        .Background("#c0392b")
                                        .Padding(4)
                                        .Text(col)
                                        .FontSize(8)
                                        .Bold()
                                        .FontColor(Colors.White);
                                }
                            });

                            foreach (var v in report.VoidRecords)
                            {
                                TableCell(table, v.OrderNumber, "#ffffff");
                                TableCell(table, v.ProductName, "#ffffff");
                                TableCellRight(table, $"{v.Quantity:N0}", "#ffffff");
                                TableCellRight(table, $"{v.Price:N0}", "#ffffff");
                                TableCellRight(table, $"{v.Total:N0}", "#ffffff", "#c0392b");
                                TableCell(table, v.IsConfirmed ? "Confirmed" : "Pending", "#ffffff");
                                TableCell(table, v.DateCreated.Split(' ')[0], "#ffffff");
                            }
                        });
                    }
                });

                // ── Footer ────────────────────────────────────────────────────
                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("POS Stock Report  ·  ").FontSize(8).FontColor("#9c9a94");
                    text.Span(report.Company.Name).FontSize(8).FontColor("#9c9a94");
                    text.Span("  ·  Page ").FontSize(8).FontColor("#9c9a94");
                    text.CurrentPageNumber().FontSize(8).FontColor("#9c9a94");
                    text.Span(" of ").FontSize(8).FontColor("#9c9a94");
                    text.TotalPages().FontSize(8).FontColor("#9c9a94");
                });
            });
        });

        return document.GeneratePdf();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────
    private static void SummaryCell(RowDescriptor row, string label, string value)
    {
        row.RelativeItem().Column(c =>
        {
            c.Item().Text(label).FontSize(7).FontColor("#9c9a94");
            c.Item().Text(value).FontSize(10).Bold().FontColor("#1a3a2a");
        });
    }

    private static void TableCell(TableDescriptor table, string text, string bg,
        string color = "#1a1915")
    {
        table.Cell()
            .Background(bg)
            .BorderBottom(0.5f)
            .BorderColor("#e2e0db")
            .Padding(4)
            .Text(text)
            .FontSize(8)
            .FontColor(color);
    }

    private static void TableCellBold(TableDescriptor table, string text, string bg,
        string color = "#1a1915")
    {
        table.Cell()
            .Background(bg)
            .BorderBottom(0.5f)
            .BorderColor("#e2e0db")
            .Padding(4)
            .Text(text)
            .FontSize(8)
            .Bold()
            .FontColor(color);
    }

    private static void TableCellRight(TableDescriptor table, string text, string bg,
        string color = "#1a1915")
    {
        table.Cell()
            .Background(bg)
            .BorderBottom(0.5f)
            .BorderColor("#e2e0db")
            .Padding(4)
            .AlignRight()
            .Text(text)
            .FontSize(8)
            .FontColor(color);
    }
}