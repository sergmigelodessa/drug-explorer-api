using Microsoft.EntityFrameworkCore;
using DrugExplorer.Domain.Entities;
using DrugExplorer.Persistence;
using DrugExplorer.Persistence.Repositories;

namespace DrugExplorer.Tests.UnitTests;

[TestClass]
public class MedicamentRepoTests
{
    [TestMethod]
    public async Task InsertAsync_WhenDrugHasAName_EnqueuesDrugIngestedOutboxMessage()
    {
        using var context = CreateContext();
        var repository = new MedicamentRepo(context);
        var drug = new Drug { GenericName = "Aspirin", BrandName = "Example" };

        await repository.InsertAsync(drug);

        var outboxMessage = await context.DrugIngestedOutboxMessages.SingleAsync();
        Assert.AreEqual("aspirin|example", outboxMessage.DrugKey);
        Assert.IsNull(outboxMessage.PublishedAtUtc);
    }

    [TestMethod]
    public async Task InsertAsync_WhenDrugHasNoNames_DoesNotEnqueueOutboxMessage()
    {
        using var context = CreateContext();
        var repository = new MedicamentRepo(context);
        var drug = new Drug { GenericName = null, BrandName = null };

        await repository.InsertAsync(drug);

        Assert.AreEqual(0, await context.DrugIngestedOutboxMessages.CountAsync());
    }

    [TestMethod]
    public async Task AddRangeAsync_EnqueuesOneOutboxMessagePerNamedDrug()
    {
        using var context = CreateContext();
        var repository = new MedicamentRepo(context);
        var drugs = new[]
        {
            new Drug { GenericName = "Aspirin", BrandName = "Example" },
            new Drug { GenericName = null, BrandName = null },
            new Drug { GenericName = "Ibuprofen", BrandName = "Advil" }
        };

        var inserted = await repository.AddRangeAsync(drugs);

        Assert.AreEqual(3, inserted);
        var drugKeys = await context.DrugIngestedOutboxMessages.Select(m => m.DrugKey).ToListAsync();
        CollectionAssert.AreEquivalent(new[] { "aspirin|example", "ibuprofen|advil" }, drugKeys);
    }

    private static DrugExplorerDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<DrugExplorerDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new DrugExplorerDbContext(options);
    }
}
