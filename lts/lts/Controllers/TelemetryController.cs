using lts.DTOs;
using lts.Interfaces;
using Microsoft.AspNetCore.Mvc;
using static lts.Constants.Constants;

[ApiController]
[Route("api/lts/v1")]
public class TelemetryController : ControllerBase
{
    private readonly ITelemetryLookupService _telemetryLookupService;

    public TelemetryController(ITelemetryLookupService telemetryLookupService)
    {
        this._telemetryLookupService = telemetryLookupService;
    }

    [HttpGet("frame")]
    public async Task<IActionResult> GetFrame([FromQuery] FrameLookupRequest request, CancellationToken ct)
    {
        FrameLookupResponse? frame = await this._telemetryLookupService.FindClosestFrameAsync(request.DroneId, request.Utc!.Value, ct);
        if (frame == null)
        {
            return NotFound(new { message = string.Format(TelemetryLookupMessages.FrameNotFound, request.DroneId, request.Utc) });
        }

        return Ok(frame);
    }
}
