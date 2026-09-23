using SIGMA_TI_API.Domain.Entities;

namespace SIGMA_TI_API.Application.Interfaces;

public interface ISensorRepository
{
    Task<IEnumerable<Sensor>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Sensor?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Device?> GetDeviceByIdAsync(int deviceId, CancellationToken cancellationToken = default);
    Task AddAsync(Sensor entity, CancellationToken cancellationToken = default);
    Task UpdateAsync(Sensor entity, CancellationToken cancellationToken = default);
    Task<bool> NameExistsAsync(string name, CancellationToken cancellationToken = default);
}
