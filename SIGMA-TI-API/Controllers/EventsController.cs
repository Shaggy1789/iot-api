using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SIGMA_TI_API.Application.Realtime;

namespace SIGMA_TI_API.Controllers;

/// <summary>
/// Server-Sent Events endpoint. Requires JWT (global auth policy / [Authorize]).
/// Format is standard EventSource-compatible:
///   event: telemetry
///   data: {...}
///
/// Clients may filter with ?types=telemetry,alert (comma-separated SSE names).
/// </summary>
[ApiController]
[Route("api/events")]
[Authorize]
public class EventsController : ControllerBase
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly IRealtimeEventService _realtimeEvents;
    private readonly ILogger<EventsController> _logger;

    public EventsController(IRealtimeEventService realtimeEvents, ILogger<EventsController> logger)
    {
        _realtimeEvents = realtimeEvents;
        _logger = logger;
    }

    /// <summary>
    /// Stream realtime events as Server-Sent Events.
    /// </summary>
    /// <param name="types">Optional comma-separated event names: telemetry,alert,device-status,sensor-status,automation,automation-failed</param>
    /// <param name="cancellationToken">Aborted when the client disconnects.</param>
    [HttpGet("stream")]
    [Produces("text/event-stream")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task Stream([FromQuery] string? types, CancellationToken cancellationToken)
    {
        var eventTypes = ParseTypes(types);
        var subscription = _realtimeEvents.Subscribe(eventTypes);

        Response.Headers.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers.Connection = "keep-alive";
        Response.Headers["X-Accel-Buffering"] = "no";

        var clientId = subscription.Id;
        _logger.LogInformation("SSE stream started for client {ClientId} (types: {Types})",
            clientId, types ?? "all");

        try
        {
            // Initial comment keeps some proxies from buffering the first bytes.
            await WriteRawAsync(": connected\n\n", cancellationToken);

            await foreach (var evt in subscription.Reader.ReadAllAsync(cancellationToken))
            {
                var json = JsonSerializer.Serialize(evt.Payload, evt.Payload.GetType(), JsonOptions);
                var frame = $"event: {evt.SseEventName}\nid: {evt.EventId}\ndata: {json}\n\n";
                await WriteRawAsync(frame, cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            _logger.LogInformation("SSE client {ClientId} disconnected (canceled)", clientId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SSE error for client {ClientId}", clientId);
        }
        finally
        {
            subscription.Dispose();
            _logger.LogInformation("SSE stream closed for client {ClientId}", clientId);
        }
    }

    private async Task WriteRawAsync(string text, CancellationToken cancellationToken)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        await Response.Body.WriteAsync(bytes, cancellationToken);
        await Response.Body.FlushAsync(cancellationToken);
    }

    private static IReadOnlyCollection<RealtimeEventType>? ParseTypes(string? types)
    {
        if (string.IsNullOrWhiteSpace(types))
            return null;

        var parsed = new List<RealtimeEventType>();
        foreach (var part in types.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var type = RealtimeEventNames.FromName(part);
            if (type.HasValue && !parsed.Contains(type.Value))
                parsed.Add(type.Value);
        }

        return parsed.Count > 0 ? parsed : null;
    }
}
