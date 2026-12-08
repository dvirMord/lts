namespace lts.Configuration;

// where the TCP gateway listens - 127.0.0.1 locally, 0.0.0.0 inside a container
public class StreamGatewayOptions
{
    public const string SectionName = "StreamGateway";

    public string Ip { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 18080;
}
