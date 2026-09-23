using SIGMA_TI_API.Domain.Entities;

namespace SIGMA_TI_API.Application.Interfaces;

public interface IDeviceRepository
{
    Task<IEnumerable<Device>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Device?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Device?> GetBySerialNumberAsync(string serialNumber, CancellationToken cancellationToken = default);
    Task AddAsync(Device entity, CancellationToken cancellationToken = default);
    Task UpdateAsync(Device entity, CancellationToken cancellationToken = default);
    Task<bool> SerialNumberExistsAsync(string serialNumber, CancellationToken cancellationToken = default);
}
