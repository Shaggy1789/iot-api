using SIGMA_TI_API.Application.Mqtt;

namespace SIGMA_TI_API.Application.Interfaces;

public interface IMqttSubscriber
{
    Task ConnectAsync(CancellationToken cancellationToken = default);
    Task DisconnectAsync(CancellationToken cancellationToken = default);
    Task SubscribeAsync(string topic, MqttQoS qos = MqttQoS.AtLeastOnce, CancellationToken cancellationToken = default);
    Task UnsubscribeAsync(string topic, CancellationToken cancellationToken = default);
    event EventHandler<MqttMessageReceivedEventArgs> MessageReceived;
    bool IsConnected { get; }
}

public sealed class MqttMessageReceivedEventArgs : EventArgs
{
    public string Topic { get; }
    public string Payload { get; }
    public MqttQoS QoS { get; }
    public bool Retain { get; }
    public DateTime ReceivedAt { get; }

    public MqttMessageReceivedEventArgs(string topic, string payload, MqttQoS qos, bool retain)
    {
        Topic = topic;
        Payload = payload;
        QoS = qos;
        Retain = retain;
        ReceivedAt = DateTime.UtcNow;
    }
}