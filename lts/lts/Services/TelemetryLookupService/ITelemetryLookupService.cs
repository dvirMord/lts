using lts.DTOs;

namespace lts.Interfaces;
public interface ITelemetryLookupService
{
    Task<FrameLookupResponse?> FindClosestFrameAsync(string droneId, DateTimeOffset utc, CancellationToken ct = default);
}