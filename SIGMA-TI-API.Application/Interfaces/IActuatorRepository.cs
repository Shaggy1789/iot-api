using SIGMA_TI_API.Domain.Entities;

namespace SIGMA_TI_API.Application.Interfaces;

public interface IActuatorRepository
{
    Task<IEnumerable<Actuator>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Actuator?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Device?> GetDeviceByIdAsync(int deviceId, CancellationToken cancellationToken = default);
    Task AddAsync(Actuator entity, CancellationToken cancellationToken = default);
    Task UpdateAsync(Actuator entity, CancellationToken cancellationToken = default);
}
