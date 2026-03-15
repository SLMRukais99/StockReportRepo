namespace PosStockApi.Models;

// These map 1-to-1 with SQLite table columns via Dapper

public class Product
{
    public int Id { get; set; }
    public int? ProductGroupId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public int PLU { get; set; }
    public string? MeasurementUnit { get; set; }
    public decimal Price { get; set; }
    public int IsTaxInclusivePrice { get; set; }
    public int? CurrencyId { get; set; }
    public int IsEnabled { get; set; }
    public decimal Cost { get; set; }
    public decimal Markup { get; set; }
    public decimal? LastPurchasePrice { get; set; }
    public string DateCreated { get; set; } = string.Empty;
}

public class ProductGroup
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int? ParentGroupId { get; set; }
}

public class Stock
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public int WarehouseId { get; set; }
    public decimal Quantity { get; set; }
}

public class Warehouse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

// Renamed to PosDocument / PosDocumentType to avoid clash with QuestPDF's Document class
public class PosDocument
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public int UserId { get; set; }
    public int? CustomerId { get; set; }
    public int DocumentTypeId { get; set; }
    public int WarehouseId { get; set; }
    public string Date { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public decimal Discount { get; set; }
    public int PaidStatus { get; set; }     // 0=Unpaid 1=Paid 2=Partial
    public string? Note { get; set; }
    public string DateCreated { get; set; } = string.Empty;
}

public class PosDocumentType
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public int DocumentCategoryId { get; set; }
    public int StockDirection { get; set; }     // 1=In (Purchase), 2=Out (Sale)
}

public class DocumentItem
{
    public int Id { get; set; }
    public int DocumentId { get; set; }
    public int ProductId { get; set; }
    public decimal Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal ProductCost { get; set; }
    public decimal Total { get; set; }
    public decimal Discount { get; set; }
    public int DiscountType { get; set; }
}

public class Payment
{
    public int Id { get; set; }
    public int DocumentId { get; set; }
    public int PaymentTypeId { get; set; }
    public decimal Amount { get; set; }
    public string Date { get; set; } = string.Empty;
}

public class PaymentType
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
}

public class Customer
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public int IsCustomer { get; set; }
    public int IsSupplier { get; set; }
}

public class Company
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public string? TaxNumber { get; set; }
    public int? CountryId { get; set; }
}

public class PosVoid
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public int UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal Total { get; set; }
    public int IsConfirmed { get; set; }
    public string? Reason { get; set; }
    public string DateCreated { get; set; } = string.Empty;
}