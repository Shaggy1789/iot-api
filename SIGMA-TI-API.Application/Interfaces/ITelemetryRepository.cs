using SIGMA_TI_API.Domain.Entities;

namespace SIGMA_TI_API.Application.Interfaces;

public interface ITelemetryRepository
{
    Task<IEnumerable<TelemetryReading>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<TelemetryReading?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IEnumerable<TelemetryReading>> GetByDeviceIdAsync(int deviceId, CancellationToken cancellationToken = default);
    Task<IEnumerable<TelemetryReading>> GetBySensorIdAsync(int sensorId, CancellationToken cancellationToken = default);
    Task<TelemetryReading?> GetLatestBySensorIdAsync(int sensorId, CancellationToken cancellationToken = default);
    Task AddAsync(TelemetryReading entity, CancellationToken cancellationToken = default);
    Task UpdateAsync(TelemetryReading entity, CancellationToken cancellationToken = default);
}
