namespace lts.Services;

public class DroneStream
{
    public List<Subscriber> Subscribers { get; } = new List<Subscriber>(); 
    public CancellationTokenSource ReaderCts { get; } = new CancellationTokenSource();
}
