using ERPInventory.Application;
using ERPInventory.Application.Features.Inventory.Product.Command.Add;
using ERPInventory.Application.Features.Inventory.Purchase.Command.Receive;
using ERPInventory.Application.Features.Inventory.Sale.Command.Create;
using ERPInventory.Application.Features.Inventory.StockTransfer.Command.Create;
using ERPInventory.Domain.Shared.Enum;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ERPInventory.Tests.Inventory.Validation;

public sealed class InventoryValidationTests
{
    [Fact]
    public void AddApplicationValidation_RegistersInventoryValidatorsAutomatically()
    {
        var services = new ServiceCollection();

        services.AddApplicationValidation();

        using var provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetService<IValidator<AddProductCommand.Request>>());
        Assert.NotNull(provider.GetService<IValidator<ReceivePurchaseCommand.Request>>());
        Assert.NotNull(provider.GetService<IValidator<CreateSaleCommand.Request>>());
        Assert.NotNull(provider.GetService<IValidator<CreateStockTransferCommand.Request>>());
    }

    [Fact]
    public async Task StockTransferValidator_RejectsInvalidRequest()
    {
        var validator = new CreateStockTransferValidator();

        var validationResult = await validator.ValidateAsync(new CreateStockTransferCommand.Request());

        Assert.False(validationResult.IsValid);
        Assert.Contains(validationResult.Errors, x => x.ErrorMessage == ErrorMessages.StockTransferRequiredFields);
        Assert.Contains(validationResult.Errors, x => x.ErrorMessage == ErrorMessages.StockTransferLinesRequired);
    }

    [Fact]
    public async Task ReceivePurchaseValidator_RejectsDuplicateProducts()
    {
        var productId = Guid.NewGuid();
        var validator = new ReceivePurchaseValidator();

        var validationResult = await validator.ValidateAsync(new ReceivePurchaseCommand.Request
        {
            Reference = "PUR-DUP",
            ReceivedAt = DateTime.UtcNow,
            SupplierId = Guid.NewGuid(),
            WarehouseId = Guid.NewGuid(),
            Lines =
            [
                new ReceivePurchaseCommand.LineRequest
                {
                    ProductId = productId,
                    Quantity = 1,
                    UnitCost = 5
                },
                new ReceivePurchaseCommand.LineRequest
                {
                    ProductId = productId,
                    Quantity = 2,
                    UnitCost = 6
                }
            ]
        });

        Assert.False(validationResult.IsValid);
        Assert.Contains(validationResult.Errors, x => x.ErrorMessage == ErrorMessages.PurchaseDuplicateProduct);
    }

    [Fact]
    public async Task CreateSaleValidator_RejectsDuplicateProducts()
    {
        var productId = Guid.NewGuid();
        var validator = new CreateSaleValidator();

        var validationResult = await validator.ValidateAsync(new CreateSaleCommand.Request
        {
            Reference = "SALE-DUP",
            SoldAt = DateTime.UtcNow,
            WarehouseId = Guid.NewGuid(),
            Lines =
            [
                new CreateSaleCommand.LineRequest
                {
                    ProductId = productId,
                    Quantity = 1,
                    UnitPrice = 10
                },
                new CreateSaleCommand.LineRequest
                {
                    ProductId = productId,
                    Quantity = 2,
                    UnitPrice = 10
                }
            ]
        });

        Assert.False(validationResult.IsValid);
        Assert.Contains(validationResult.Errors, x => x.ErrorMessage == ErrorMessages.SaleDuplicateProduct);
    }
}
