using Microsoft.EntityFrameworkCore;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Domain.Entities;
using SIGMA_TI_API.Infrastructure.Data;

namespace SIGMA_TI_API.Infrastructure.Repositories;

public class DeviceRepository : IDeviceRepository
{
    private readonly SigmaTiDbContext _dbContext;
    public DeviceRepository(SigmaTiDbContext dbContext) { _dbContext = dbContext; }
    public async Task<IEnumerable<Device>> GetAllAsync(CancellationToken cancellationToken = default) => await _dbContext.Devices.ToListAsync(cancellationToken);
    public async Task<Device?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => await _dbContext.Devices.FindAsync(new object[] { id }, cancellationToken);
    public async Task<Device?> GetBySerialNumberAsync(string serialNumber, CancellationToken cancellationToken = default) => await _dbContext.Devices.FirstOrDefaultAsync(e => e.SerialNumber == serialNumber, cancellationToken);
    public async Task AddAsync(Device entity, CancellationToken cancellationToken = default) { await _dbContext.Devices.AddAsync(entity, cancellationToken); await _dbContext.SaveChangesAsync(cancellationToken); }
    public async Task UpdateAsync(Device entity, CancellationToken cancellationToken = default) { _dbContext.Devices.Update(entity); await _dbContext.SaveChangesAsync(cancellationToken); }
    public async Task<bool> SerialNumberExistsAsync(string serialNumber, CancellationToken cancellationToken = default) => await _dbContext.Devices.AnyAsync(e => e.SerialNumber == serialNumber, cancellationToken);
}
