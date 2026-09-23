using Microsoft.EntityFrameworkCore;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Domain.Entities;
using SIGMA_TI_API.Infrastructure.Data;

namespace SIGMA_TI_API.Infrastructure.Repositories;

public class SensorRepository : ISensorRepository
{
    private readonly SigmaTiDbContext _dbContext;
    public SensorRepository(SigmaTiDbContext dbContext) { _dbContext = dbContext; }
    public async Task<IEnumerable<Sensor>> GetAllAsync(CancellationToken cancellationToken = default) => await _dbContext.Sensors.ToListAsync(cancellationToken);
    public async Task<Sensor?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => await _dbContext.Sensors.FindAsync(new object[] { id }, cancellationToken);
    public async Task<Device?> GetDeviceByIdAsync(int deviceId, CancellationToken cancellationToken = default) => await _dbContext.Devices.FindAsync(new object[] { deviceId }, cancellationToken);
    public async Task<bool> NameExistsAsync(string name, CancellationToken cancellationToken = default) => await _dbContext.Sensors.AnyAsync(e => e.Name == name, cancellationToken);
    public async Task AddAsync(Sensor entity, CancellationToken cancellationToken = default) { await _dbContext.Sensors.AddAsync(entity, cancellationToken); await _dbContext.SaveChangesAsync(cancellationToken); }
    public async Task UpdateAsync(Sensor entity, CancellationToken cancellationToken = default) { _dbContext.Sensors.Update(entity); await _dbContext.SaveChangesAsync(cancellationToken); }
}
