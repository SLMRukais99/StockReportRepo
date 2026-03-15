using Dapper;
using Microsoft.Data.Sqlite;
using PosStockApi.DTOs;
using PosStockApi.Models;

namespace PosStockApi.Services;

public interface ISqliteReportService
{
    StockReportResponse GenerateReport(string dbFilePath, string source, string fileName);
}

public class SqliteReportService : ISqliteReportService
{
    public StockReportResponse GenerateReport(string dbFilePath, string source, string fileName)
    {
        using var conn = new SqliteConnection($"Data Source={dbFilePath};Mode=ReadOnly");
        conn.Open();

        // ── Fetch all raw data ────────────────────────────────────────────────
        var company = conn.QueryFirstOrDefault<Company>("SELECT * FROM Company LIMIT 1") ?? new();
        var warehouses = conn.Query<Warehouse>("SELECT * FROM Warehouse").ToList();
        var products = conn.Query<Product>("SELECT * FROM Product WHERE IsEnabled = 1").ToList();
        var groups = conn.Query<ProductGroup>("SELECT * FROM ProductGroup").ToList();
        var stockEntries = conn.Query<Stock>("SELECT * FROM Stock").ToList();
        var documents = conn.Query<PosDocument>("SELECT * FROM Document ORDER BY Date DESC").ToList();
        var docTypes = conn.Query<PosDocumentType>("SELECT * FROM DocumentType").ToList();
        var docItems = conn.Query<DocumentItem>("SELECT * FROM DocumentItem").ToList();
        var payments = conn.Query<Payment>("SELECT * FROM Payment").ToList();
        var paymentTypes = conn.Query<PaymentType>("SELECT * FROM PaymentType").ToList();
        var customers = conn.Query<Customer>("SELECT * FROM Customer").ToList();
        var voids = conn.Query<PosVoid>("SELECT * FROM PosVoid ORDER BY DateCreated DESC").ToList();

        // ── Map stock items ───────────────────────────────────────────────────
        var stockItems = products.Select(p =>
        {
            var stockEntry = stockEntries.FirstOrDefault(s => s.ProductId == p.Id);
            var warehouse = stockEntry != null
                ? warehouses.FirstOrDefault(w => w.Id == stockEntry.WarehouseId)
                : null;
            var group = groups.FirstOrDefault(g => g.Id == p.ProductGroupId);

            decimal qty = stockEntry?.Quantity ?? 0;

            // Sales lines for this product
            var salesLines = docItems.Where(di =>
            {
                var doc = documents.FirstOrDefault(d => d.Id == di.DocumentId);
                var dt = doc != null ? docTypes.FirstOrDefault(t => t.Id == doc.DocumentTypeId) : null;
                return di.ProductId == p.Id && dt?.StockDirection == 2; // 2 = stock OUT = sale
            }).ToList();

            decimal totalSold = salesLines.Sum(l => l.Quantity);
            decimal revenue = salesLines.Sum(l => l.Total);
            decimal cogs = salesLines.Sum(l => l.Quantity * l.ProductCost);
            decimal profit = revenue - cogs;
            decimal margin = revenue > 0 ? Math.Round(profit / revenue * 100, 2) : 0;

            string status = qty < 0 ? "negative" : qty == 0 ? "out" : "ok";

            return new StockItemDto
            {
                ProductId = p.Id,
                Code = p.Code,
                Name = p.Name,
                Plu = p.PLU,
                Unit = p.MeasurementUnit,
                GroupName = group?.Name,
                WarehouseName = warehouse?.Name ?? "—",
                Price = p.Price,
                Cost = p.Cost,
                Markup = p.Markup,
                Quantity = qty,
                StockValue = qty * p.Cost,
                TotalSold = totalSold,
                Revenue = revenue,
                Cogs = cogs,
                GrossProfit = profit,
                MarginPercent = margin,
                StockStatus = status,
            };
        }).ToList();

        // ── Map sales documents ───────────────────────────────────────────────
        var salesDocuments = documents.Select(d =>
        {
            var docType = docTypes.FirstOrDefault(t => t.Id == d.DocumentTypeId);
            var customer = customers.FirstOrDefault(c => c.Id == d.CustomerId);
            var payment = payments.FirstOrDefault(p => p.DocumentId == d.Id);
            var payType = payment != null ? paymentTypes.FirstOrDefault(pt => pt.Id == payment.PaymentTypeId) : null;

            var lines = docItems.Where(di => di.DocumentId == d.Id).Select(di =>
            {
                var product = products.FirstOrDefault(p => p.Id == di.ProductId);
                return new DocumentLineDto
                {
                    ProductId = di.ProductId,
                    ProductName = product?.Name ?? $"Product #{di.ProductId}",
                    Quantity = di.Quantity,
                    Price = di.Price,
                    Total = di.Total,
                };
            }).ToList();

            string paidLabel = d.PaidStatus switch
            {
                1 => "Paid",
                2 => "Partial",
                _ => "Unpaid"
            };

            return new SalesDocumentDto
            {
                Id = d.Id,
                Number = d.Number,
                Date = d.Date.Split(' ')[0],
                DocTypeName = docType?.Name ?? "—",
                DocTypeCode = docType?.Code ?? "—",
                CustomerName = customer?.Name ?? "—",
                Total = d.Total,
                PaidStatus = paidLabel,
                PaymentType = payType?.Name ?? "—",
                Lines = lines,
            };
        }).ToList();

        // ── Map void records ──────────────────────────────────────────────────
        var voidRecords = voids.Select(v => new VoidRecordDto
        {
            Id = v.Id,
            OrderNumber = v.OrderNumber,
            ProductName = v.ProductName,
            Quantity = v.Quantity,
            Price = v.Price,
            Total = v.Total,
            IsConfirmed = v.IsConfirmed == 1,
            Reason = v.Reason,
            DateCreated = v.DateCreated.Split('.')[0],
        }).ToList();

        // ── Summary ───────────────────────────────────────────────────────────
        decimal totalRevenue = stockItems.Sum(s => s.Revenue);
        decimal totalCOGS = stockItems.Sum(s => s.Cogs);
        decimal totalProfit = totalRevenue - totalCOGS;

        var summary = new ReportSummaryDto
        {
            TotalProducts = stockItems.Count,
            OutOfStockCount = stockItems.Count(s => s.StockStatus == "out"),
            NegativeStockCount = stockItems.Count(s => s.StockStatus == "negative"),
            TotalStockValue = stockItems.Sum(s => s.StockValue),
            TotalRevenue = totalRevenue,
            TotalCogs = totalCOGS,
            TotalGrossProfit = totalProfit,
            OverallMarginPercent = totalRevenue > 0 ? Math.Round(totalProfit / totalRevenue * 100, 2) : 0,
            TotalVoids = voidRecords.Count,
            TotalVoidValue = voidRecords.Sum(v => v.Total),
        };

        return new StockReportResponse
        {
            Source = source,
            FileName = fileName,
            Company = new CompanyDto
            {
                Id = company.Id,
                Name = company.Name,
                Address = company.Address,
                City = company.City,
                PhoneNumber = company.PhoneNumber,
                Email = company.Email,
                TaxNumber = company.TaxNumber,
            },
            Warehouses = warehouses.Select(w => new WarehouseDto { Id = w.Id, Name = w.Name }).ToList(),
            StockItems = stockItems,
            SalesDocuments = salesDocuments,
            VoidRecords = voidRecords,
            Summary = summary,
        };
    }
}