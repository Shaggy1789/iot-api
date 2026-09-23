using FluentAssertions;
using SIGMA_TI_API.Application.Realtime;
using Xunit;

namespace SIGMA_TI_API.Tests.Realtime;

public class RealtimeEventServiceTests
{
    private static RealtimeEvent MakeEvent(RealtimeEventType type = RealtimeEventType.TelemetryReceived) =>
        new()
        {
            EventType = type,
            DeviceId = 1,
            Payload = new TelemetryEventPayload { DeviceId = 1, SensorId = 1, SensorType = "temperature", Value = 25.5m }
        };

    [Fact]
    public void Publish_WithNoSubscribers_DoesNotThrow()
    {
        var service = new RealtimeEventService();

        var act = () => service.Publish(MakeEvent());

        act.Should().NotThrow();
        service.EventsPublished.Should().Be(1);
    }

    [Fact]
    public async Task Publish_SingleSubscriber_ReceivesEvent()
    {
        var service = new RealtimeEventService();
        using var sub = service.Subscribe();

        service.Publish(MakeEvent());

        var received = await sub.Reader.ReadAsync();
        received.EventType.Should().Be(RealtimeEventType.TelemetryReceived);
        received.DeviceId.Should().Be(1);
        received.EventId.Should().NotBeNullOrWhiteSpace();
        received.SseEventName.Should().Be("telemetry");
    }

    [Fact]
    public async Task Publish_MultipleSubscribers_AllReceiveEvent()
    {
        var service = new RealtimeEventService();
        using var sub1 = service.Subscribe();
        using var sub2 = service.Subscribe();
        using var sub3 = service.Subscribe();

        service.Publish(MakeEvent(RealtimeEventType.AlertCreated));

        (await sub1.Reader.ReadAsync()).EventType.Should().Be(RealtimeEventType.AlertCreated);
        (await sub2.Reader.ReadAsync()).EventType.Should().Be(RealtimeEventType.AlertCreated);
        (await sub3.Reader.ReadAsync()).EventType.Should().Be(RealtimeEventType.AlertCreated);
    }

    [Fact]
    public async Task Publish_RespectsTypeFilter()
    {
        var service = new RealtimeEventService();
        using var alertOnly = service.Subscribe(new[] { RealtimeEventType.AlertCreated });
        using var telemetryOnly = service.Subscribe(new[] { RealtimeEventType.TelemetryReceived });

        service.Publish(MakeEvent(RealtimeEventType.TelemetryReceived));

        // alertOnly should not receive telemetry
        alertOnly.Reader.TryRead(out _).Should().BeFalse();

        // telemetryOnly should receive it
        telemetryOnly.Reader.TryRead(out var evt).Should().BeTrue();
        evt!.EventType.Should().Be(RealtimeEventType.TelemetryReceived);
    }

    [Fact]
    public void Unsubscribe_RemovesSubscription_AndCompletesChannel()
    {
        var service = new RealtimeEventService();
        var sub = service.Subscribe();
        service.SubscriberCount.Should().Be(1);

        sub.Dispose();

        service.SubscriberCount.Should().Be(0);
        sub.Reader.Completion.IsCompleted.Should().BeTrue();

        // Publishing after dispose should not throw
        var act = () => service.Publish(MakeEvent());
        act.Should().NotThrow();
    }

    [Fact]
    public async Task SubscriberDisconnect_PreventsFurtherDelivery()
    {
        var service = new RealtimeEventService();
        var sub = service.Subscribe();

        service.Publish(MakeEvent());
        (await sub.Reader.ReadAsync()).EventType.Should().Be(RealtimeEventType.TelemetryReceived);

        sub.Dispose();
        service.Publish(MakeEvent(RealtimeEventType.AlertCreated));

        // Channel completed — no more items
        sub.Reader.TryRead(out _).Should().BeFalse();
        service.SubscriberCount.Should().Be(0);
    }

    [Fact]
    public async Task ConcurrentPublish_IsThreadSafe()
    {
        var service = new RealtimeEventService();
        using var sub = service.Subscribe();

        var tasks = Enumerable.Range(0, 8).Select(i => Task.Run(() =>
        {
            for (var j = 0; j < 50; j++)
            {
                service.Publish(MakeEvent());
            }
        }));

        await Task.WhenAll(tasks);

        service.EventsPublished.Should().Be(400);

        var received = 0;
        while (sub.Reader.TryRead(out _))
            received++;

        received.Should().BeGreaterThan(0);
        received.Should().BeLessThanOrEqualTo(400);
    }

    [Fact]
    public async Task Backpressure_SlowClient_DropsOldest_DoesNotBlockPublisher()
    {
        // Capacity 5: publishing 50 events must not block; oldest dropped for slow client.
        var service = new RealtimeEventService(queueCapacity: 5);
        using var sub = service.Subscribe();

        for (var i = 0; i < 50; i++)
        {
            var act = () => service.Publish(MakeEvent());
            act.Should().NotThrow();
        }

        var buffered = 0;
        while (sub.Reader.TryRead(out _))
            buffered++;

        buffered.Should().BeLessThanOrEqualTo(5);
        service.EventsPublished.Should().Be(50);
    }

    [Fact]
    public void RealtimeEventNames_RoundTrip()
    {
        foreach (RealtimeEventType type in Enum.GetValues<RealtimeEventType>())
        {
            var name = RealtimeEventNames.For(type);
            name.Should().NotBe("unknown");
            RealtimeEventNames.FromName(name).Should().Be(type);
        }
    }

    [Fact]
    public void Payloads_DoNotContainSecrets()
    {
        // Sanity: payload types only expose UI-safe fields (compile-time typed).
        var telemetry = new TelemetryEventPayload { DeviceId = 1, SensorId = 1, SensorType = "temperature", Value = 1m };
        var alert = new AlertEventPayload { AlertId = 1, DeviceId = 1, AlertType = "x", Severity = "Warning", Message = "m" };
        var automation = new AutomationEventPayload { DeviceId = 1, RuleId = 1, RuleName = "r", Success = true };

        telemetry.GetType().GetProperties().Should().NotContain(p => p.Name.Contains("Password", StringComparison.OrdinalIgnoreCase));
        alert.GetType().GetProperties().Should().NotContain(p => p.Name.Contains("Token", StringComparison.OrdinalIgnoreCase));
        automation.GetType().GetProperties().Should().NotContain(p => p.Name.Contains("Secret", StringComparison.OrdinalIgnoreCase));
    }
}
