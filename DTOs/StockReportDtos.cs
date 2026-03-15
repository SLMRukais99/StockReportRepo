namespace PosStockApi.DTOs;

public class StockReportResponse
{
    public string Source { get; set; } = "local";
    public string FileName { get; set; } = string.Empty;
    public string GeneratedAt { get; set; } = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

    public CompanyDto Company { get; set; } = new();
    public List<WarehouseDto> Warehouses { get; set; } = [];
    public List<StockItemDto> StockItems { get; set; } = [];
    public List<SalesDocumentDto> SalesDocuments { get; set; } = [];
    public List<VoidRecordDto> VoidRecords { get; set; } = [];
    public ReportSummaryDto Summary { get; set; } = new();
}

public class CompanyDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public string? TaxNumber { get; set; }
}

public class WarehouseDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class StockItemDto
{
    public int ProductId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;

    // FIX: renamed from PLU → Plu so it serializes to "plu" not "pLU"
    public int Plu { get; set; }
    public string? Unit { get; set; }
    public string? GroupName { get; set; }
    public string WarehouseName { get; set; } = string.Empty;

    public decimal Price { get; set; }
    public decimal Cost { get; set; }
    public decimal Markup { get; set; }

    public decimal Quantity { get; set; }
    public decimal StockValue { get; set; }

    public decimal TotalSold { get; set; }
    public decimal Revenue { get; set; }

    // FIX: renamed from COGS → Cogs so it serializes to "cogs" not "cOGS"
    public decimal Cogs { get; set; }
    public decimal GrossProfit { get; set; }
    public decimal MarginPercent { get; set; }

    public string StockStatus { get; set; } = "ok";
}

public class SalesDocumentDto
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string Date { get; set; } = string.Empty;
    public string DocTypeName { get; set; } = string.Empty;
    public string DocTypeCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public string PaidStatus { get; set; } = "Unpaid";
    public string PaymentType { get; set; } = string.Empty;
    public List<DocumentLineDto> Lines { get; set; } = [];
}

public class DocumentLineDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal Total { get; set; }
}

public class VoidRecordDto
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal Total { get; set; }
    public bool IsConfirmed { get; set; }
    public string? Reason { get; set; }
    public string DateCreated { get; set; } = string.Empty;
}

public class ReportSummaryDto
{
    public int TotalProducts { get; set; }
    public int OutOfStockCount { get; set; }
    public int NegativeStockCount { get; set; }
    public decimal TotalStockValue { get; set; }
    public decimal TotalRevenue { get; set; }

    // FIX: renamed from TotalCOGS → TotalCogs
    public decimal TotalCogs { get; set; }
    public decimal TotalGrossProfit { get; set; }
    public decimal OverallMarginPercent { get; set; }
    public int TotalVoids { get; set; }
    public decimal TotalVoidValue { get; set; }
}