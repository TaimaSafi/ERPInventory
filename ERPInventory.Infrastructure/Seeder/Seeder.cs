using ERPInventory.Infrastructure.Data;

using Microsoft.Extensions.DependencyInjection;

namespace ERPInventory.Infrastructure.Seeder;

public static class Seeder
{
    public static async Task SeedData(IServiceProvider serviceProvider)
    {
        var context = serviceProvider.GetRequiredService<AppDbContext>();

        await SeedMethods.SeedUsers(context);

        await SeedMethods.SeedInventoryData(context);

        await SeedMethods.SeedInventoryTransactions(context);
    }
}
