using System.Collections.Concurrent;
using System.Threading.Channels;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace SIGMA_TI_API.Application.Realtime;

/// <summary>
/// In-process event hub using bounded <see cref="Channel{T}"/> per subscriber.
///
/// Backpressure strategy: each subscriber has a bounded channel (default capacity 100)
/// with <see cref="BoundedChannelFullMode.DropOldest"/>. When a client is slow:
/// - its oldest undelivered events are dropped for that client only
/// - publishers never block and other clients are unaffected
/// - drops are counted and logged at Debug for observability.
///
/// Thread safety: subscribers live in a ConcurrentDictionary; Publish snapshots
/// the values and uses TryWrite (lock-free). Safe from MQTT consumers, hosted
/// services, and controllers concurrently.
/// </summary>
public sealed class RealtimeEventService : IRealtimeEventService
{
    public const int DefaultQueueCapacity = 100;

    private readonly ConcurrentDictionary<Guid, RealtimeSubscription> _subscriptions = new();
    private readonly ILogger<RealtimeEventService> _logger;
    private readonly int _queueCapacity;
    private long _eventsPublished;
    private long _eventsDropped;

    public RealtimeEventService(
        ILogger<RealtimeEventService>? logger = null,
        int queueCapacity = DefaultQueueCapacity)
    {
        _logger = logger ?? NullLogger<RealtimeEventService>.Instance;
        _queueCapacity = queueCapacity > 0 ? queueCapacity : DefaultQueueCapacity;
    }

    public int SubscriberCount => _subscriptions.Count;

    public long EventsPublished => Interlocked.Read(ref _eventsPublished);

    public long EventsDropped => Interlocked.Read(ref _eventsDropped);

    public void Publish(RealtimeEvent realtimeEvent)
    {
        ArgumentNullException.ThrowIfNull(realtimeEvent);

        if (_subscriptions.IsEmpty)
        {
            Interlocked.Increment(ref _eventsPublished);
            return;
        }

        foreach (var subscription in _subscriptions.Values)
        {
            if (!subscription.Accepts(realtimeEvent.EventType))
                continue;

            if (!subscription.Writer.TryWrite(realtimeEvent))
            {
                // BoundedChannelFullMode.DropOldest should make TryWrite succeed
                // after evicting; if the channel is completed, count as drop.
                Interlocked.Increment(ref _eventsDropped);
                _logger.LogDebug(
                    "Dropped event {EventId} ({EventType}) for subscription {SubscriptionId} (channel completed or full)",
                    realtimeEvent.EventId, realtimeEvent.EventType, subscription.Id);
            }
        }

        var published = Interlocked.Increment(ref _eventsPublished);
        _logger.LogDebug(
            "Published realtime event {EventId} ({EventType}) to {SubscriberCount} subscribers (total published: {Published})",
            realtimeEvent.EventId, realtimeEvent.EventType, _subscriptions.Count, published);
    }

    public RealtimeSubscription Subscribe(IReadOnlyCollection<RealtimeEventType>? eventTypes = null)
    {
        var channel = Channel.CreateBounded<RealtimeEvent>(new BoundedChannelOptions(_queueCapacity)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false,
            AllowSynchronousContinuations = false
        });

        var subscription = new RealtimeSubscription(channel, eventTypes, Unsubscribe);
        _subscriptions[subscription.Id] = subscription;

        _logger.LogInformation(
            "SSE client connected: subscription {SubscriptionId} (active: {SubscriberCount})",
            subscription.Id, _subscriptions.Count);

        return subscription;
    }

    public void Unsubscribe(Guid subscriptionId)
    {
        if (_subscriptions.TryRemove(subscriptionId, out var subscription))
        {
            subscription.Writer.TryComplete();
            _logger.LogInformation(
                "SSE client disconnected: subscription {SubscriptionId} (active: {SubscriberCount})",
                subscriptionId, _subscriptions.Count);
        }
    }
}
