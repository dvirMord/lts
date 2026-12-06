using lts.DTOs;
using lts.Interfaces;
using System.Net;
using static lts.Constants.Constants;

namespace lts.Services;
public class UavManagerClient : IUavManagerClient
{
    private readonly HttpClient _httpClient;

    public UavManagerClient(HttpClient httpClient)
    {
        this._httpClient = httpClient;
    }

    public async Task<int?> GetTelemetryPartitionAsync(string droneId, CancellationToken ct = default)
    {
        HttpResponseMessage response = await this._httpClient.GetAsync(
            string.Format(UavManagerApi.DeviceById, droneId), ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
        response.EnsureSuccessStatusCode();
        UavDeviceDto? device = await response.Content.ReadFromJsonAsync<UavDeviceDto>(ct);
        if (device == null)
        {
            return null;
        }
        foreach (var channel in device.Channels)
        {
            if(channel.Type == UavManagerApi.TelemetryChannelType)
            {
                return channel.KafkaPartition;
            }
        }
        return null;    
    }
}