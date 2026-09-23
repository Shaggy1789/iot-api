using SIGMA_TI_API.Domain.Entities;

namespace SIGMA_TI_API.Application.Interfaces;

public interface IAlertRepository
{
    Task<IEnumerable<Alert>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Alert?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IEnumerable<Alert>> GetByDeviceIdAsync(int deviceId, CancellationToken cancellationToken = default);
    Task<IEnumerable<Alert>> GetUnresolvedAsync(CancellationToken cancellationToken = default);
    Task AddAsync(Alert entity, CancellationToken cancellationToken = default);
    Task UpdateAsync(Alert entity, CancellationToken cancellationToken = default);
    Task<bool> NameExistsAsync(string alertType, CancellationToken cancellationToken = default);
}
