using System.Text.Json;
using Azure.Messaging.ServiceBus;
using DrugExplorer.Application.Interfaces;
using DrugExplorer.Contracts.Indexing;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DrugExplorer.Infrastructure.Messaging;

// Mirrors DrugExplorer.Microservices' Indexing.Api OutboxPublisher: periodically drains
// unpublished DrugIngestedOutboxMessage rows into Service Bus using the shared, versioned
// DrugIngested contract. Only registered when Service Bus is configured (see Program.cs);
// unpublished rows simply accumulate until it is.
public sealed class DrugIngestedOutboxPublisher(
    IDrugIngestedOutbox outbox,
    ServiceBusSender sender,
    ILogger<DrugIngestedOutboxPublisher> logger) : BackgroundService
{
    private const int BatchSize = 100;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PublishPendingAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "DrugIngested outbox publishing failed; pending events will be retried.");
            }

            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
        }
    }

    public async Task PublishPendingAsync(CancellationToken cancellationToken)
    {
        foreach (var item in await outbox.GetUnpublishedAsync(BatchSize, cancellationToken))
        {
            var ingested = new DrugIngested
            {
                MessageId = item.Id,
                CorrelationId = item.CorrelationId,
                OccurredAtUtc = item.OccurredAtUtc,
                DrugKey = item.DrugKey
            };
            var message = new ServiceBusMessage(BinaryData.FromString(
                JsonSerializer.Serialize(ingested, JsonOptions)))
            {
                MessageId = item.Id.ToString(),
                CorrelationId = item.CorrelationId.ToString(),
                Subject = nameof(DrugIngested),
                ContentType = "application/json"
            };
            await sender.SendMessageAsync(message, cancellationToken);
            await outbox.MarkPublishedAsync(item.Id, cancellationToken);
            logger.LogInformation("Published DrugIngested for {DrugKey}", item.DrugKey);
        }
    }
}
