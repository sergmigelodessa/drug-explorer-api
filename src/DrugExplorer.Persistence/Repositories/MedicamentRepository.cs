using Microsoft.EntityFrameworkCore;
using DrugExplorer.Application.Interfaces;
using DrugExplorer.Application.Services;
using DrugExplorer.Domain.Entities;

namespace DrugExplorer.Persistence.Repositories;

public class MedicamentRepo : IMedicamentRepository
{
    private readonly DrugExplorerDbContext _context;

    public MedicamentRepo(DrugExplorerDbContext context)
    {
        _context = context;
    }

    public async Task<Drug> InsertAsync(
        Drug drug,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(drug);

        _context.Drugs.Add(drug);
        EnqueueDrugIngestedEvent(drug);
        await _context.SaveChangesAsync(cancellationToken);

        return drug;
    }

    public async Task<Drug?> GetAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Drugs
            .AsNoTracking()
            .FirstOrDefaultAsync(drug => drug.Id == id, cancellationToken);
    }

    public async Task<HashSet<string>> GetExistingOpenFdaIdsAsync(CancellationToken cancellationToken = default)
    {
        var ids = await _context.Drugs
            .AsNoTracking()
            .Where(m => m.OpenFdaId != null)
            .Select(m => m.OpenFdaId!)
            .ToListAsync(cancellationToken);

        return new HashSet<string>(ids);
    }

    public async Task<Dictionary<string, int>> GetGenericNameCountsAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Drugs
            .AsNoTracking()
            .Where(drug => drug.GenericName != null && drug.GenericName != "")
            .GroupBy(drug => drug.GenericName!.Trim().ToUpper())
            .Select(group => new { GenericName = group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.GenericName, item => item.Count, cancellationToken);
    }

    public async Task<List<Drug>> GetPageAsync(
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        return await _context.Drugs
            .AsNoTracking()
            .OrderBy(drug => drug.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> AddRangeAsync(
        IEnumerable<Drug> drugs,
        CancellationToken cancellationToken = default)
    {
        var toInsert = drugs.ToList();
        if (toInsert.Count == 0)
        {
            return 0;
        }

        _context.Drugs.AddRange(toInsert);
        foreach (var drug in toInsert)
        {
            EnqueueDrugIngestedEvent(drug);
        }
        await _context.SaveChangesAsync(cancellationToken);

        return toInsert.Count;
    }

    // Writes the outbox row in the same SaveChanges call as the Drug insert so the event
    // is never lost; a background publisher drains unpublished rows into Service Bus.
    private void EnqueueDrugIngestedEvent(Drug drug)
    {
        var drugKey = DrugChunks.BuildDrugKey(drug.GenericName, drug.BrandName);
        if (drugKey.Length == 0)
        {
            return;
        }

        _context.DrugIngestedOutboxMessages.Add(new DrugIngestedOutboxMessage
        {
            DrugKey = drugKey
        });
    }
}