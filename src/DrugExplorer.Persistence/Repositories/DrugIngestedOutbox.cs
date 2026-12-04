using Microsoft.EntityFrameworkCore;
using DrugExplorer.Application.Interfaces;

namespace DrugExplorer.Persistence.Repositories;

public class DrugIngestedOutbox : IDrugIngestedOutbox
{
    private readonly DrugExplorerDbContext _context;

    public DrugIngestedOutbox(DrugExplorerDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<DrugIngestedOutboxItem>> GetUnpublishedAsync(
        int batchSize,
        CancellationToken cancellationToken = default)
    {
        return await _context.DrugIngestedOutboxMessages
            .AsNoTracking()
            .Where(message => message.PublishedAtUtc == null)
            .OrderBy(message => message.OccurredAtUtc)
            .Take(batchSize)
            .Select(message => new DrugIngestedOutboxItem(message.Id, message.CorrelationId, message.DrugKey, message.OccurredAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task MarkPublishedAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await _context.DrugIngestedOutboxMessages
            .Where(message => message.Id == id)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(message => message.PublishedAtUtc, DateTimeOffset.UtcNow),
                cancellationToken);
    }
}
