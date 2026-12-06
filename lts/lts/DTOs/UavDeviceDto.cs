namespace lts.DTOs;

// the part of uav-manager's DeviceRo that LTS needs (GET /devices/:id)
public class UavDeviceDto
{
    public string Id { get; set; } = string.Empty;
    public List<UavChannelDto> Channels { get; set; } = new();
}

// the part of uav-manager's ChannelRo that LTS needs - kafkaPartition is set only on TELEMETRY channels
public class UavChannelDto
{
    public string Id { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public int? KafkaPartition { get; set; }
}
