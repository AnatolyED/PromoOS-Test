using PromoOS.Web.Contracts;
using PromoOS.Web.Infrastructure.Publishers.Repositories;

namespace PromoOS.Tests;

public class MockRabbitPublisher : IRabbitPublisher
{
    public TaskCompletedEvent? TaskCompletedEvent { get; set; }
    public int PublishCallCount { get; private set; }

    public Task PublishAsync(TaskCompletedEvent publish, CancellationToken cancellationToken)
    {
        TaskCompletedEvent = publish;
        PublishCallCount += 1;
        return Task.CompletedTask;
    }
}