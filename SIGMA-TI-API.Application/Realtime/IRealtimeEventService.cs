namespace SIGMA_TI_API.Application.Realtime;

/// <summary>
/// Internal event hub: producers publish, SSE consumers subscribe.
/// Thread-safe; implementors must not block publishers on slow clients.
/// </summary>
public interface IRealtimeEventService
{
    /// <summary>
    /// Publish an event to all current subscribers. Never throws for empty subscriber sets.
    /// Safe to call from any thread (MQTT consumers, hosted services, controllers).
    /// </summary>
    void Publish(RealtimeEvent realtimeEvent);

    /// <summary>
    /// Create a new subscription with a bounded queue (backpressure per client).
    /// </summary>
    RealtimeSubscription Subscribe(IReadOnlyCollection<RealtimeEventType>? eventTypes = null);

    /// <summary>
    /// Remove a subscription and complete its channel (frees resources).
    /// </summary>
    void Unsubscribe(Guid subscriptionId);

    /// <summary>
    /// Number of active subscribers (for health/diagnostics).
    /// </summary>
    int SubscriberCount { get; }
}

/// <summary>
/// A single SSE client's subscription. Owns a bounded channel for backpressure.
/// </summary>
public sealed class RealtimeSubscription : IDisposable
{
    public Guid Id { get; }
    public System.Threading.Channels.ChannelReader<RealtimeEvent> Reader { get; }
    internal System.Threading.Channels.ChannelWriter<RealtimeEvent> Writer { get; }
    internal IReadOnlyCollection<RealtimeEventType>? EventTypes { get; }
    internal DateTime CreatedAt { get; } = DateTime.UtcNow;

    private readonly Action<Guid>? _onDispose;
    private int _disposed;

    internal RealtimeSubscription(
        System.Threading.Channels.Channel<RealtimeEvent> channel,
        IReadOnlyCollection<RealtimeEventType>? eventTypes,
        Action<Guid>? onDispose)
    {
        Id = Guid.NewGuid();
        Reader = channel.Reader;
        Writer = channel.Writer;
        EventTypes = eventTypes;
        _onDispose = onDispose;
    }

    public bool Accepts(RealtimeEventType type) =>
        EventTypes is null || EventTypes.Contains(type);

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;

        Writer.TryComplete();
        _onDispose?.Invoke(Id);
    }
}
