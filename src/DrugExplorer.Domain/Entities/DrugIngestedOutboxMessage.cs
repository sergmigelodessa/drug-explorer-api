namespace DrugExplorer.Domain.Entities;

// Transactional outbox row written in the same SaveChanges call as a Drug insert/update,
// so the "a drug was ingested" fact is never lost even if the downstream publisher or
// Service Bus is temporarily unavailable. A background publisher (see
// DrugExplorer.Infrastructure.Messaging.DrugIngestedOutboxPublisher) reads unpublished
// rows and emits the versioned DrugIngested contract.
public class DrugIngestedOutboxMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CorrelationId { get; set; } = Guid.NewGuid();

    public string DrugKey { get; set; } = string.Empty;

    public DateTimeOffset OccurredAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? PublishedAtUtc { get; set; }
}
