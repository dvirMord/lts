using System.Text.Json;
using System.Text.Json.Serialization;

namespace lts.DTOs;
public class FrameLookupResponse
{
    [JsonPropertyName("Telemetry")]
    public RaycastRequestDto? Telemetry { get; init; }

    [JsonPropertyName("TelemetryUtc")]
    public DateTimeOffset TelemetryUtc { get; init; }

    [JsonPropertyName("GapMs")]
    public double GapMs { get; init; }
}
