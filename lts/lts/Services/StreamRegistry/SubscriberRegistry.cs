using Confluent.Kafka;
using lts.Interfaces;
using lts.DTOs;
using System.Text.Json;
using static lts.Constants.Constants;

namespace lts.Services;
public class SubscriberRegistry : ISubscriberRegistry
{
    private readonly Dictionary<string, DroneStream> _droneStreamByDroneId = new();
    private readonly SemaphoreSlim _semaphore = new(1, 1);
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<SubscriberRegistry> _logger;
    private readonly IKafkaConsumerFactory _kafkaConsumerFactory;

    public SubscriberRegistry(IKafkaConsumerFactory kafkaConsumerFactory, IServiceScopeFactory scopeFactory, ILogger<SubscriberRegistry> logger)
    {
        this._kafkaConsumerFactory = kafkaConsumerFactory;
        this._scopeFactory = scopeFactory;
        this._logger = logger;
    }

    public async Task<Subscriber> SubscribeAsync(string droneId)
    {
        await _semaphore.WaitAsync();
        try
        {
            if (!_droneStreamByDroneId.TryGetValue(droneId, out var droneStream))
            {
                droneStream = new DroneStream();
                _droneStreamByDroneId[droneId] = droneStream;
                _ = Task.Run(() => this.ReadDroneAsync(droneId, droneStream, droneStream.ReaderCts.Token));
            }
            Subscriber newSubscriber = new Subscriber(droneId);
            droneStream.Subscribers.Add(newSubscriber);
            return newSubscriber;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task UnsubscribeAsync(Subscriber subscriber)
    {
        await _semaphore.WaitAsync();
        try
        {
            this._droneStreamByDroneId.TryGetValue(subscriber.DroneId, out var droneStream);
            droneStream?.Subscribers.Remove(subscriber);
            subscriber.Queue.Writer.TryComplete();
            if (droneStream?.Subscribers.Count == 0)
            {
                _droneStreamByDroneId.Remove(subscriber.DroneId);
                droneStream.ReaderCts.Cancel();
                droneStream.ReaderCts.Dispose();
            }
        }
        finally
        {
            _semaphore.Release();
        }
    }

    private async Task ReadDroneAsync(string droneId, DroneStream droneStream, CancellationToken ct)
    {
        int? partition = await this.GetPartitionAsync(droneId, ct);

        if (partition == null)
        {
            this._logger.LogWarning(StreamRegistryMessages.NoTelemetryPartition, droneId);
            await this.CloseDroneAsync(droneId, droneStream);
            return;
        }

        using var consumer = this._kafkaConsumerFactory.CreateConsumer(partition.Value);
        this._logger.LogInformation(StreamRegistryMessages.ReaderStarted, droneId, partition);
        try
        {
            while (!ct.IsCancellationRequested)
            {
                var result = consumer.ConsumeTelemetryFrames(ct);
                if (result?.Message?.Value is null)
                {
                    continue;
                }

                await this.ProcessConsumeResultAsync(result, droneStream);
            }
        }
        catch (ConsumeException ex)
        {
            this._logger.LogError(ex, StreamRegistryMessages.ConsumeError, ex.Error.Reason);
        }
        catch (OperationCanceledException)
        {
            this._logger.LogInformation(StreamRegistryMessages.ReaderStopped, droneId, partition);
        }
        catch (Exception ex)
        {
            this._logger.LogError(ex, StreamRegistryMessages.ReaderError, droneId, partition);
        }
        finally
        {
            consumer.Close();
            await this.CloseDroneAsync(droneId, droneStream);
            this._logger.LogInformation(StreamRegistryMessages.ReaderClosed, droneId, partition);
        }

    }
    private async Task<int?> GetPartitionAsync(string droneId, CancellationToken ct)
    {
        using var scope = this._scopeFactory.CreateScope();
        var uavManagerClient = scope.ServiceProvider.GetRequiredService<IUavManagerClient>();
        return await uavManagerClient.GetTelemetryPartitionAsync(droneId, ct);
    }
    private async Task ProcessConsumeResultAsync(ConsumeResult<string?, string> result, DroneStream droneStream)
    {
        KafkaTelemetryFrame? frame = TryDeserializeFrame(result.Message.Value);
        if (frame is null)
        {
            this._logger.LogInformation(
                StreamRegistryMessages.UnreadablePayload,
                result.Partition.Value,
                result.Offset.Value,
                result.Message.Value);
            return;
        }

        Subscriber[] subscribers = await this.GetSubscribersAsync(droneStream);
        Broadcast(subscribers, frame.ToRaycastRequest());
    }

    private static KafkaTelemetryFrame? TryDeserializeFrame(string rawJson)
    {
        try
        {
            return JsonSerializer.Deserialize<KafkaTelemetryFrame>(rawJson);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private async Task<Subscriber[]> GetSubscribersAsync(DroneStream droneStream)
    {
        await _semaphore.WaitAsync();
        try
        {
            return droneStream.Subscribers.ToArray();
        }
        finally
        {
            _semaphore.Release();
        }
    }

    private static void Broadcast(Subscriber[] subscribers, RaycastRequestDto frame)
    {
        foreach (var subscriber in subscribers)
        {
            subscriber.Queue.Writer.TryWrite(frame);
        }
    }
    private async Task CloseDroneAsync(string droneId, DroneStream droneStream)
    {
        await _semaphore.WaitAsync();
        try
        {
            if (this._droneStreamByDroneId.TryGetValue(droneId, out var currentStream) 
                && currentStream == droneStream)
            {
                this._droneStreamByDroneId.Remove(droneId);
                foreach (var subscriber in currentStream.Subscribers)
                {
                    subscriber.Queue.Writer.TryComplete();
                }
                currentStream.ReaderCts.Cancel();
                currentStream.ReaderCts.Dispose();
            }
        }
        finally
        {
            _semaphore.Release();
        }
    }
}
