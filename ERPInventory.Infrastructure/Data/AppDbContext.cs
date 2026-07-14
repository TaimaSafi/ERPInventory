using ERPInventory.Application.Abstraction.Persistence;
using ERPInventory.Domain.Models.Base;
using ERPInventory.Domain.Models.Inventory;
using ERPInventory.Domain.Models.Product;
using ERPInventory.Domain.Models.Purchase;
using ERPInventory.Domain.Models.Sale;
using ERPInventory.Domain.Models.Stock;
using ERPInventory.Domain.Models.Supplier;
using ERPInventory.Domain.Models.User;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;
using System.Data;
using System.Reflection;
using System.Security.Claims;

namespace ERPInventory.Infrastructure.Data;

public class AppDbContext : DbContext, IAppDbContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    public AppDbContext(DbContextOptions<AppDbContext> options, IHttpContextAccessor httpContextAccessor) : base(options)
    {
        _httpContextAccessor = httpContextAccessor;
    }
    public static class DbContextExtensions
    {
        public static void SetIsValidQueryFilter<T>(ModelBuilder builder) where T : BaseModel
        {
            builder.Entity<T>().HasQueryFilter((T e) => e.IsValid);
        }
    }

    private void ConfigureAuditRelations<TEntity>(ModelBuilder modelBuilder) where TEntity : BaseModel
    {
        var entity = modelBuilder.Entity<TEntity>();

        entity.Property(x => x.CreatedById)
            .HasColumnName("CreatedBy");

        entity.HasOne(x => x.CreatedBy)
            .WithMany()
            .HasForeignKey(x => x.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);
    }



    #region User

    public DbSet<UserModel> User { get; set; }
    public DbSet<SessionModel> Session { get; set; }

    public DbSet<WarehouseModel> Warehouses { get; set; }
    public DbSet<SupplierModel> Suppliers { get; set; }
    public DbSet<ProductCategoryModel> ProductCategories { get; set; }
    public DbSet<ProductModel> Products { get; set; }
    public DbSet<PurchaseModel> Purchases { get; set; }
    public DbSet<PurchaseLineModel> PurchaseLines { get; set; }
    public DbSet<InventoryBatchModel> InventoryBatches { get; set; }
    public DbSet<SaleModel> Sales { get; set; }
    public DbSet<SaleLineModel> SaleLines { get; set; }
    public DbSet<StockAllocationModel> StockAllocations { get; set; }
    public DbSet<StockTransferModel> StockTransfers { get; set; }
    public DbSet<StockTransferLineModel> StockTransferLines { get; set; }
    public DbSet<StockTransferAllocationModel> StockTransferAllocations { get; set; }

    #endregion

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);


        foreach (IMutableEntityType entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(BaseModel).IsAssignableFrom(entityType.ClrType))
            {
                typeof(DbContextExtensions).GetMethod("SetIsValidQueryFilter", BindingFlags.Static | BindingFlags.Public).MakeGenericMethod(entityType.ClrType).Invoke(null, new object[1] { modelBuilder });

                typeof(AppDbContext)
                    .GetMethod(nameof(ConfigureAuditRelations), BindingFlags.Instance | BindingFlags.NonPublic)!
                    .MakeGenericMethod(entityType.ClrType)
                    .Invoke(this, new object[] { modelBuilder });
            }

        }
    }

    public async Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> operation,
        CancellationToken cancellationToken = default)
    {
        var executionStrategy = Database.CreateExecutionStrategy();

        await executionStrategy.ExecuteAsync(async () =>
        {
            await using var transaction =
                await Database.BeginTransactionAsync(
                    IsolationLevel.ReadCommitted,
                    cancellationToken);

            try
            {
                await operation(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        });
    }

    public override Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        ApplyAuditFields();

        return base.SaveChangesAsync(cancellationToken);
    }

    public override int SaveChanges()
    {
        ApplyAuditFields();

        return base.SaveChanges();
    }

    private void ApplyAuditFields()
    {
        var userId = GetUserId();
        var now = DateTime.UtcNow;

        foreach (var entry in ChangeTracker.Entries<BaseModel>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAt = now;
                    entry.Entity.CreatedById = userId;
                    entry.Entity.IsValid = true;

                    entry.Entity.UpdatedAt = null;
                    entry.Entity.UpdatedBy = null;
                    break;

                case EntityState.Modified:
                    entry.Entity.UpdatedAt = now;
                    entry.Entity.UpdatedBy = userId;

                    // منع تغيير بيانات الإنشاء عند التعديل
                    entry.Property(x => x.CreatedAt).IsModified = false;
                    entry.Property(x => x.CreatedById).IsModified = false;
                    break;
            }
        }
    }

    private Guid? GetUserId()
    {
        var value = _httpContextAccessor.HttpContext?
          .User?
          .FindFirstValue(ClaimTypes.NameIdentifier);

        return Guid.TryParse(value, out var userId)
            ? userId
            : null;
    }

}

