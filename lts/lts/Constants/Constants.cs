namespace lts.Constants;

public static class Constants
{
    public static class SwaggerConfig
    {
        public const string Title = "LTS API";
        public const string Version = "v1";
        public const string Description = "Live Telemetry Streamer - frame lookup by time";
        public const string Endpoint = "/swagger/v1/swagger.json";
        public const string RoutePrefix = "";
        public const string LocalUrl = "http://localhost:5094";
    }

    public static class Logging
    {
        public const string SwaggerUrl = "Swagger UI is running at: {0}";
        public const string ApplicationStarted = "LTS API started successfully";
        public const string ApplicationStarting = "LTS API is starting...";
        public const string EnvironmentDev = "Running in Development mode";
        public const string EnvironmentProd = "Running in Production mode";
        public const string KafkaConsumeError = "Kafka consume error: {0}";
    }

    public static class UavManagerApi
    {
        // appsettings.json keys
        public const string BaseUrlKey = "UavManager:BaseUrl";

        // uav-manager REST routes, relative to the base url
        public const string Devices = "devices";
        public const string DeviceById = "devices/{0}";

        // ChannelRo.type of the channel that carries the Kafka partition
        public const string TelemetryChannelType = "TELEMETRY";
    }

    public static class KafkaDefaults
    {
        public const string SectionName = "KafkaConsumer";
        public const string BootstrapServers = "localhost:9092";
        public const string Topic = "telemetry.packets.raw";
        public const string LookupGroupId = "raven-lts-lookup";
        public const string GroupIdPrefix = "raven-consumer";
        public const string GroupIdFormat = "{0}-{1}-{2}";
    }

    public static class TelemetryLookup
    {
        // records read on each side of the found offset - 10 in total, enough for a stable median
        public const int WindowHalfSize = 5;
        public const int KafkaQueryTimeoutSeconds = 5;
        public const int ConsumeTimeoutSeconds = 1;
    }

    public static class StreamRegistry
    {
        // about one second of frames at the fastest drone we have (~30 per second)
        public const int SubscriberQueueCapacity = 30;
    }

    public static class StreamRegistryMessages
    {
        public const string NoTelemetryPartition = "Drone {DroneId} has no telemetry partition in uav-manager - closing its subscribers.";
        public const string ReaderStarted = "Kafka reader for drone {DroneId} started on partition {Partition}.";
        public const string ReaderStopped = "Kafka reader for drone {DroneId} stopped (partition {Partition}).";
        public const string ReaderError = "Kafka reader for drone {DroneId} failed (partition {Partition}).";
        public const string ReaderClosed = "Kafka reader for drone {DroneId} closed (partition {Partition}).";
        public const string ConsumeError = "Kafka consume error: {Reason}";
        public const string UnreadablePayload = "[Partition {Partition} | Offset {Offset}] Not a telemetry frame, skipped: {Data}";
    }

    public static class StreamGatewayConfig
    {
        public const string Ip = "127.0.0.1";
        public const int Port = 18080;
        public const string LineDelimiter = "\n";
    }

    public static class StreamGatewayMessages
    {
        public const string ListeningStarted = "Stream gateway listening on {Ip}:{Port}";
        public const string ClientConnected = "Stream gateway client connected: {RemoteEndpoint}";
        public const string ListenerStopped = "Stream gateway listener stopped.";
        public const string ListenerError = "Stream gateway listener failed.";
        public const string EmptyRequest = "Client {RemoteEndpoint} sent no request (empty line or disconnected).";
        public const string RejectedRequest = "Client {RemoteEndpoint} request rejected: type '{Type}', drone '{DroneId}'.";
        public const string ClientSubscribed = "Client {RemoteEndpoint} subscribed to drone {DroneId}.";
        public const string ClientDisconnected = "Client {RemoteEndpoint} left drone {DroneId}.";
        public const string StreamingError = "Streaming to client {RemoteEndpoint} failed.";
        public const string InvalidRequestJson = "Client {RemoteEndpoint} sent a request that is not valid JSON: {Line}";
    }

    public static class TelemetryLookupMessages
    {
        public const string FrameNotFound = "No telemetry frame found for Drone ID '{0}' at UTC '{1}'.";
    }
}
