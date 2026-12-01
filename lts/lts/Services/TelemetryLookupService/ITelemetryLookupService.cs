using lts.DTOs;

namespace lts.Interfaces;
public interface ITelemetryLookupService
{
    FrameLookupResponse? FindClosestFrame(string droneId, DateTimeOffset utc);
}