using lts.Configuration;
using lts.DTOs;
using lts.Interfaces;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using static lts.Constants.Constants;

namespace lts.Services;
public class StreamGatewayServer: BackgroundService
{
    private TcpListener? _tcpListener;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };
    private readonly ILogger<StreamGatewayServer> _logger;
    private readonly ISubscriberRegistry _subscriberRegistry;
    private readonly StreamGatewayOptions _options;

    public StreamGatewayServer(ILogger<StreamGatewayServer> logger, ISubscriberRegistry subscriberRegistry, IOptions<StreamGatewayOptions> options)
    {
        this._logger = logger;
        this._subscriberRegistry = subscriberRegistry;
        this._options = options.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
       await this.AcceptLoop(ct);
    }

    private async Task AcceptLoop(CancellationToken ct)
    {
        try
        {
            this._tcpListener = new TcpListener(IPAddress.Parse(this._options.Ip), this._options.Port);
            this._tcpListener.Start();
            this._logger.LogInformation(StreamGatewayMessages.ListeningStarted, this._options.Ip, this._options.Port);

            while (!ct.IsCancellationRequested)
            {
                TcpClient genericClient = await this._tcpListener.AcceptTcpClientAsync(ct);
                this._logger.LogInformation(StreamGatewayMessages.ClientConnected, genericClient.Client.RemoteEndPoint);
                _ = Task.Run(() => this.HandleClientAsync(genericClient, ct));
            }
        }
        catch (OperationCanceledException)
        {
            this._logger.LogInformation(StreamGatewayMessages.ListenerStopped);
        }
        catch (Exception ex)
        {
            this._logger.LogError(ex, StreamGatewayMessages.ListenerError);
        }
        finally
        {
            this._tcpListener?.Stop();
        }
    }

    private async Task HandleClientAsync(TcpClient client, CancellationToken ct)
    {
        StreamRequest? request = await this.ReadRequestAsync(client, ct);
        if (request == null || request.Type != StreamRequestType.LiveStream || request.DroneId == null)
        {
            if (request != null)
            {
                this._logger.LogWarning(StreamGatewayMessages.RejectedRequest, client.Client.RemoteEndPoint, request.Type, request.DroneId);
            }
            client.Close();
            return;
        }
        Subscriber subscriber = await this._subscriberRegistry.SubscribeAsync(request.DroneId);
        this._logger.LogInformation(StreamGatewayMessages.ClientSubscribed, client.Client.RemoteEndPoint, request.DroneId);
        try
        {
            await this.StreamFramesToClientAsync(client, subscriber, ct);
        }
        catch (IOException)
        {
            // the client closed the connection - normal, the finally below logs it
        }
        catch (OperationCanceledException)
        {
            // LTS is shutting down
        }
        catch (Exception ex)
        {
            this._logger.LogError(ex, StreamGatewayMessages.StreamingError, client.Client.RemoteEndPoint);
        }
        finally
        {
            await this._subscriberRegistry.UnsubscribeAsync(subscriber);
            this._logger.LogInformation(StreamGatewayMessages.ClientDisconnected, client.Client.RemoteEndPoint, request.DroneId);
            client.Close();
            client.Dispose();
        }   
    }
    private async Task<StreamRequest?> ReadRequestAsync(TcpClient client, CancellationToken ct)
    {
        using var reader = new StreamReader(client.GetStream(), leaveOpen: true);
        string? line = await reader.ReadLineAsync(ct);
        if (string.IsNullOrWhiteSpace(line))
        {
            this._logger.LogWarning(StreamGatewayMessages.EmptyRequest, client.Client.RemoteEndPoint);
            return null;
        }
        try
        {
            return JsonSerializer.Deserialize<StreamRequest>(line, JsonOptions);
        }
        catch (JsonException)
        {
            this._logger.LogWarning(StreamGatewayMessages.InvalidRequestJson, client.Client.RemoteEndPoint, line);
            return null;
        }
    }

    private async Task StreamFramesToClientAsync(TcpClient client, Subscriber subscriber, CancellationToken ct)
    {
        NetworkStream socket = client.GetStream();
        await foreach (RaycastRequestDto frame in subscriber.Queue.Reader.ReadAllAsync(ct))
        {
            byte[] line = ToJsonLine(frame);
            await socket.WriteAsync(line, ct);
        }
    }
    private static byte[] ToJsonLine(RaycastRequestDto frame)
    {
        string json = JsonSerializer.Serialize(frame);
        return Encoding.UTF8.GetBytes(json + StreamGatewayConfig.LineDelimiter);
    }
}
