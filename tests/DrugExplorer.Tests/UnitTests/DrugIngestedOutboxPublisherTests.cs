using System.Text.Json;
using Azure.Messaging.ServiceBus;
using DrugExplorer.Application.Interfaces;
using DrugExplorer.Contracts.Indexing;
using DrugExplorer.Infrastructure.Messaging;
using Microsoft.Extensions.Logging.Abstractions;

namespace DrugExplorer.Tests.UnitTests;

[TestClass]
public sealed class DrugIngestedOutboxPublisherTests
{
    [TestMethod]
    public async Task PublishesContractAndMarksItemOnlyAfterSend()
    {
        var item = new DrugIngestedOutboxItem(Guid.NewGuid(), Guid.NewGuid(), "aspirin|example", DateTimeOffset.UtcNow);
        var outbox = new FakeOutbox(item);
        var sender = new FakeSender();
        var publisher = new DrugIngestedOutboxPublisher(outbox, sender, NullLogger<DrugIngestedOutboxPublisher>.Instance);

        await publisher.PublishPendingAsync(CancellationToken.None);

        var message = sender.Messages.Single();
        var body = JsonSerializer.Deserialize<DrugIngested>(message.Body.ToString(), new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.IsNotNull(body);
        Assert.AreEqual(item.Id, body.MessageId);
        Assert.AreEqual(item.CorrelationId, body.CorrelationId);
        Assert.AreEqual(item.DrugKey, body.DrugKey);
        Assert.AreEqual(item.CorrelationId.ToString(), message.CorrelationId);
        Assert.AreEqual(item.Id.ToString(), message.MessageId);
        Assert.IsTrue(outbox.Published);
    }

    [TestMethod]
    public async Task FailedSendLeavesItemUnpublished()
    {
        var outbox = new FakeOutbox(NewItem());
        var sender = new FakeSender { FailSend = true };
        var publisher = new DrugIngestedOutboxPublisher(outbox, sender, NullLogger<DrugIngestedOutboxPublisher>.Instance);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => publisher.PublishPendingAsync(CancellationToken.None));

        Assert.IsFalse(outbox.Published);
    }

    private static DrugIngestedOutboxItem NewItem() =>
        new(Guid.NewGuid(), Guid.NewGuid(), "aspirin|example", DateTimeOffset.UtcNow);

    private sealed class FakeOutbox(DrugIngestedOutboxItem item) : IDrugIngestedOutbox
    {
        public bool Published { get; private set; }
        public Task<IReadOnlyList<DrugIngestedOutboxItem>> GetUnpublishedAsync(int batchSize, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<DrugIngestedOutboxItem>>(Published ? [] : [item]);
        public Task MarkPublishedAsync(Guid id, CancellationToken cancellationToken = default)
        {
            Assert.AreEqual(item.Id, id);
            Published = true;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeSender : ServiceBusSender
    {
        public List<ServiceBusMessage> Messages { get; } = [];
        public bool FailSend { get; set; }
        public override Task SendMessageAsync(ServiceBusMessage message, CancellationToken cancellationToken = default)
        {
            if (FailSend) throw new InvalidOperationException("send failed");
            Messages.Add(message);
            return Task.CompletedTask;
        }
    }
}
