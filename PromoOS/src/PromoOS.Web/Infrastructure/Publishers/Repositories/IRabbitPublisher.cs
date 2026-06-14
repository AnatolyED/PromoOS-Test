using PromoOS.Web.Contracts;

namespace PromoOS.Web.Infrastructure.Publishers.Repositories;

public interface IRabbitPublisher
{
    Task PublishAsync(TaskCompletedEvent publish, CancellationToken cancellationToken);
}
