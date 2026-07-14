namespace ERPInventory.Domain.Shared.Enum;

public class ErrorMessages
{

    public static string EmailConfirmed => nameof(EmailConfirmed);
    public static string Forbidden => nameof(Forbidden);
    public static string UnAuthenticated => nameof(UnAuthenticated);
    public static string UserNotFound => nameof(UserNotFound);
    public static string EmailAlreadyExist => nameof(EmailAlreadyExist);
    public static string InvalidEmailOrPassword => nameof(InvalidEmailOrPassword);
    public static string ProductNotFound => nameof(ProductNotFound);
    public static string ProductRequiredFields => nameof(ProductRequiredFields);
    public static string ProductSkuAlreadyExists => nameof(ProductSkuAlreadyExists);
    public static string LowStockThresholdInvalid => nameof(LowStockThresholdInvalid);
    public static string ProductCategoryNotFound => nameof(ProductCategoryNotFound);
    public static string ProductCategoryNameRequired => nameof(ProductCategoryNameRequired);
    public static string ProductCategoryNameAlreadyExists => nameof(ProductCategoryNameAlreadyExists);
    public static string ProductCategoryContainsActiveProducts => nameof(ProductCategoryContainsActiveProducts);
    public static string WarehouseNotFound => nameof(WarehouseNotFound);
    public static string WarehouseRequiredFields => nameof(WarehouseRequiredFields);
    public static string WarehouseCodeAlreadyExists => nameof(WarehouseCodeAlreadyExists);
    public static string SupplierNotFound => nameof(SupplierNotFound);
    public static string SupplierRequiredFields => nameof(SupplierRequiredFields);
    public static string SupplierCodeAlreadyExists => nameof(SupplierCodeAlreadyExists);
    public static string PurchaseRequiredFields => nameof(PurchaseRequiredFields);
    public static string PurchaseLinesRequired => nameof(PurchaseLinesRequired);
    public static string PurchaseReferenceAlreadyExists => nameof(PurchaseReferenceAlreadyExists);
    public static string PurchaseLineInvalid => nameof(PurchaseLineInvalid);
    public static string PurchaseDuplicateProduct => nameof(PurchaseDuplicateProduct);
    public static string SaleRequiredFields => nameof(SaleRequiredFields);
    public static string SaleLinesRequired => nameof(SaleLinesRequired);
    public static string SaleReferenceAlreadyExists => nameof(SaleReferenceAlreadyExists);
    public static string SaleLineInvalid => nameof(SaleLineInvalid);
    public static string SaleDuplicateProduct => nameof(SaleDuplicateProduct);
    public static string InsufficientStock => nameof(InsufficientStock);
    public static string InventoryConcurrencyConflict => nameof(InventoryConcurrencyConflict);
    public static string StockTransferRequiredFields => nameof(StockTransferRequiredFields);
    public static string StockTransferLinesRequired => nameof(StockTransferLinesRequired);
    public static string StockTransferReferenceAlreadyExists => nameof(StockTransferReferenceAlreadyExists);
    public static string StockTransferLineInvalid => nameof(StockTransferLineInvalid);
    public static string StockTransferDuplicateProduct => nameof(StockTransferDuplicateProduct);
    public static string StockTransferWarehousesMustBeDifferent => nameof(StockTransferWarehousesMustBeDifferent);
    public static string ReportDateRangeRequired => nameof(ReportDateRangeRequired);
    public static string ReportDateRangeInvalid => nameof(ReportDateRangeInvalid);
}
