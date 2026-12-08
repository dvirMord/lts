using Confluent.Kafka;
using lts.Configuration;
using lts.DTOs;
using lts.Interfaces;
using Microsoft.Extensions.Options;
using System.Text.Json;
using static lts.Constants.Constants;

namespace lts.Services;
public class TelemetryLookupService: ITelemetryLookupService
{
    private readonly IOptions<KafkaConsumerConfig> _kafkaConfig;
    private readonly IUavManagerClient _uavManagerClient;

    public TelemetryLookupService(IOptions<KafkaConsumerConfig> kafka, IUavManagerClient uavManagerClient)
    {
        this._kafkaConfig = kafka;
        this._uavManagerClient = uavManagerClient;
    }

    public async Task<FrameLookupResponse?> FindClosestFrameAsync(string droneId, DateTimeOffset utc, CancellationToken ct = default)
    {
        int? partition = await this._uavManagerClient.GetTelemetryPartitionAsync(droneId, ct);
        if (partition == null)
        {
            return null;
        }

        using var consumer = this.CreateLookupConsumer();
        var tp = new TopicPartition(this._kafkaConfig.Value.Topic, new Partition(partition.Value));
        List<ConsumeResult<string?, string>> window = ReadWindowAround(consumer, tp, utc);

        ConsumeResult<string?, string>? closest = FindClosestRecord(window, utc);
        double? medianIntervalMs = MedianIntervalMs(window);
        if (closest == null || medianIntervalMs == null)
        {
            return null;
        }

        TimeSpan gap = GapFrom(closest, utc);
        if (gap.TotalMilliseconds > medianIntervalMs)
        {
            return null;
        }

        return BuildResponse(closest, gap);
    }

    private IConsumer<string?, string> CreateLookupConsumer()
    {
        var config = new ConsumerConfig
        {
            BootstrapServers = this._kafkaConfig.Value.BootstrapServers,
            GroupId = KafkaDefaults.LookupGroupId,
            EnableAutoCommit = false
        };
        return new ConsumerBuilder<string?, string>(config).Build();
    }

    private static Offset FindOffsetAt(IConsumer<string?, string> consumer, TopicPartition tp, DateTimeOffset utc, WatermarkOffsets range)
    {
        var found = consumer.OffsetsForTimes(
            new[] { new TopicPartitionTimestamp(tp, new Timestamp(utc.UtcDateTime)) },
            TimeSpan.FromSeconds(TelemetryLookup.KafkaQueryTimeoutSeconds));

        // End means no record at or after this time - the closest one can only be at the end
        if (found[0].Offset == Offset.End)
        {
            return range.High;
        }
        return found[0].Offset;
    }

    private static List<ConsumeResult<string?, string>> ReadWindowAround(IConsumer<string?, string> consumer, TopicPartition tp, DateTimeOffset utc)
    {
        WatermarkOffsets range = consumer.QueryWatermarkOffsets(tp, TimeSpan.FromSeconds(TelemetryLookup.KafkaQueryTimeoutSeconds));
        Offset offset = FindOffsetAt(consumer, tp, utc, range);

        long start = Math.Max(range.Low, offset - TelemetryLookup.WindowHalfSize);
        long end = Math.Min(range.High, offset + TelemetryLookup.WindowHalfSize);
        consumer.Assign(new TopicPartitionOffset(tp, start));

        var window = new List<ConsumeResult<string?, string>>();
        for (long i = start; i < end; i++)
        {
            var result = consumer.Consume(TimeSpan.FromSeconds(TelemetryLookup.ConsumeTimeoutSeconds));
            if (result == null)
            {
                break;
            }
            window.Add(result);
        }
        return window;
    }

    private static ConsumeResult<string?, string>? FindClosestRecord(List<ConsumeResult<string?, string>> window, DateTimeOffset utc)
    {
        ConsumeResult<string?, string>? closest = null;
        TimeSpan closestGap = TimeSpan.MaxValue;
        foreach (var record in window)
        {
            TimeSpan gap = GapFrom(record, utc);
            if (gap < closestGap)
            {
                closest = record;
                closestGap = gap;
            }
        }
        return closest;
    }

    // the normal time between two records of this drone; null when there are too few records to tell
    private static double? MedianIntervalMs(List<ConsumeResult<string?, string>> window)
    {
        var intervals = new List<double>();
        for (int i = 1; i < window.Count; i++)
        {
            intervals.Add((RecordTime(window[i]) - RecordTime(window[i - 1])).TotalMilliseconds);
        }

        if (intervals.Count == 0)
        {
            return null;
        }
        intervals.Sort();
        return intervals[intervals.Count / 2];
    }

    private static FrameLookupResponse? BuildResponse(ConsumeResult<string?, string> record, TimeSpan gap)
    {
        KafkaTelemetryFrame? frame;
        try
        {
            frame = JsonSerializer.Deserialize<KafkaTelemetryFrame>(record.Message.Value);
        }
        catch (JsonException)
        {
            return null;
        }

        if (frame == null)
        {
            return null;
        }

        return new FrameLookupResponse
        {
            Telemetry = frame.ToRaycastRequest(),
            TelemetryUtc = RecordTime(record),
            GapMs = gap.TotalMilliseconds
        };
    }

    private static DateTimeOffset RecordTime(ConsumeResult<string?, string> record)
    {
        return new DateTimeOffset(record.Message.Timestamp.UtcDateTime);
    }

    private static TimeSpan GapFrom(ConsumeResult<string?, string> record, DateTimeOffset utc)
    {
        return (RecordTime(record) - utc).Duration();
    }
}
