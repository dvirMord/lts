using lts.DTOs;
using System.Threading.Channels;
using static lts.Constants.Constants;

namespace lts.Services;

public class Subscriber
{
    public string Id { get; }
    public string DroneId { get; }
    public Channel<RaycastRequestDto> Queue { get; }

    public Subscriber(string droneId)
    {   
        this.Id = Guid.NewGuid().ToString();
        this.DroneId = droneId;
        var options = new BoundedChannelOptions(StreamRegistry.SubscriberQueueCapacity)
        {
            FullMode = BoundedChannelFullMode.DropOldest
        };
        this.Queue = Channel.CreateBounded<RaycastRequestDto>(options);
    }
}
