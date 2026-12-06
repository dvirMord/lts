namespace lts.DTOs;

public enum StreamRequestType
{
    LiveStream,
    GetFrame
}
public sealed class StreamRequest
{
    public StreamRequestType? Type { get; init; }
    public string? DroneId { get; init; }
}