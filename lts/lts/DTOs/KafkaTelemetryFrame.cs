using System.Text.Json;
using System.Text.Json.Serialization;

namespace lts.DTOs;
public class KafkaTelemetryFrame
{
    [JsonPropertyName("PrecisionTimeStamp")]
    public string PrecisionTimeStamp { get; set; } = string.Empty;

    [JsonPropertyName("PlatformTailNumber")]
    public string PlatformTailNumber { get; set; } = string.Empty;

    [JsonPropertyName("PlatformHeadingAngle")]
    public string? PlatformHeadingAngle { get; set; }

    [JsonPropertyName("PlatformPitchAngle")]
    public string? PlatformPitchAngle { get; set; }

    [JsonPropertyName("PlatformRollAngle")]
    public string? PlatformRollAngle { get; set; }

    [JsonPropertyName("SensorLatitude")]
    public string? SensorLatitude { get; set; }

    [JsonPropertyName("SensorLongitude")]
    public string? SensorLongitude { get; set; }

    [JsonPropertyName("SensorTrueAltitude")]
    public string? SensorTrueAltitude { get; set; }

    [JsonPropertyName("SensorRelativeAzimuthAngle")]
    public string? SensorRelativeAzimuthAngle { get; set; }

    [JsonPropertyName("SensorRelativeElevationAngle")]
    public string? SensorRelativeElevationAngle { get; set; }

    [JsonPropertyName("FrameCenterLatitude")]
    public string? FrameCenterLatitude { get; set; }

    [JsonPropertyName("FrameCenterLongitude")]
    public string? FrameCenterLongitude { get; set; }

    [JsonPropertyName("FrameCenterElevation")]
    public string? FrameCenterElevation { get; set; }

    [JsonPropertyName("MissionID")]
    public string? MissionID { get; set; }

    [JsonPropertyName("PlatformDesignation")]
    public string? PlatformDesignation { get; set; }

    [JsonPropertyName("SensorHorizontalFieldOfView")]
    public string? SensorHorizontalFieldOfView { get; set; } 

    [JsonPropertyName("SensorVerticalFieldOfView")]
    public string? SensorVerticalFieldOfView { get; set; } 

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalFields { get; set; }

    public RaycastRequestDto ToRaycastRequest()
    {
        return new RaycastRequestDto
        {
            SensorLatitude = ParseDoubleOrNull(SensorLatitude),
            SensorLongitude = ParseDoubleOrNull(SensorLongitude),
            SensorAltitudeMeters = ParseDoubleOrNull(SensorTrueAltitude),
            PlatformHeadingDeg = ParseDoubleOrNull(PlatformHeadingAngle),
            PlatformPitchDeg = ParseDoubleOrNull(PlatformPitchAngle),
            PlatformRollDeg = ParseDoubleOrNull(PlatformRollAngle),
            GimbalAzimuthDeg = ParseDoubleOrNull(SensorRelativeAzimuthAngle),
            GimbalElevationDeg = ParseDoubleOrNull(SensorRelativeElevationAngle),
            FrameCenterLatitude = ParseDoubleOrNull(FrameCenterLatitude),
            FrameCenterLongitude = ParseDoubleOrNull(FrameCenterLongitude),
            FrameCenterElevation = ParseDoubleOrNull(FrameCenterElevation),
            HorizontalFovDeg = ParseDoubleOrNull(SensorHorizontalFieldOfView),
            VerticalFovDeg = ParseDoubleOrNull(SensorVerticalFieldOfView)
        };
    }

    private static double? ParseDoubleOrNull(string? value)
    {
        return double.TryParse(value, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var result)
            ? result
            : null;
    }
}
