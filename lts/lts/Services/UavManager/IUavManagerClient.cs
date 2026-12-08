namespace lts.Interfaces;
public interface IUavManagerClient
{
    Task<int?> GetTelemetryPartitionAsync(string droneId, CancellationToken ct = default);
}
