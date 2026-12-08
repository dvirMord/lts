using lts.Services;
namespace lts.Interfaces;
public interface ISubscriberRegistry
{
    Task<Subscriber> SubscribeAsync(string droneId);
    Task UnsubscribeAsync(Subscriber subscriber);
}
