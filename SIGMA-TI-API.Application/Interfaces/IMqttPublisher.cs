using SIGMA_TI_API.Application.Mqtt;

namespace SIGMA_TI_API.Application.Interfaces;

public interface IMqttPublisher
{
    Task PublishAsync(
        string topic,
        object payload,
        MqttQoS qos = MqttQoS.AtLeastOnce,
        bool retain = false,
        CancellationToken cancellationToken = default);

    Task PublishAsync<T>(
        string topic,
        T payload,
        MqttQoS qos = MqttQoS.AtLeastOnce,
        bool retain = false,
        CancellationToken cancellationToken = default)
        where T : class;
}