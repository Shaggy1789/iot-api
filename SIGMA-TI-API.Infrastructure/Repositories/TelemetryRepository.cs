using Microsoft.EntityFrameworkCore;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Domain.Entities;
using SIGMA_TI_API.Infrastructure.Data;

namespace SIGMA_TI_API.Infrastructure.Repositories;

public class TelemetryRepository : ITelemetryRepository
{
    private readonly SigmaTiDbContext _dbContext;
    public TelemetryRepository(SigmaTiDbContext dbContext) { _dbContext = dbContext; }
    public async Task<IEnumerable<TelemetryReading>> GetAllAsync(CancellationToken cancellationToken = default) => await _dbContext.TelemetryReadings.ToListAsync(cancellationToken);
    public async Task<TelemetryReading?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => await _dbContext.TelemetryReadings.FindAsync(new object[] { id }, cancellationToken);
    public async Task<IEnumerable<TelemetryReading>> GetByDeviceIdAsync(int deviceId, CancellationToken cancellationToken = default) => await _dbContext.TelemetryReadings.Where(e => e.DeviceId == deviceId).ToListAsync(cancellationToken);
    public async Task<IEnumerable<TelemetryReading>> GetBySensorIdAsync(int sensorId, CancellationToken cancellationToken = default) => await _dbContext.TelemetryReadings.Where(e => e.SensorId == sensorId).ToListAsync(cancellationToken);
    public async Task<TelemetryReading?> GetLatestBySensorIdAsync(int sensorId, CancellationToken cancellationToken = default) => await _dbContext.TelemetryReadings.Where(e => e.SensorId == sensorId).OrderByDescending(e => e.Timestamp).FirstOrDefaultAsync(cancellationToken);
    public async Task AddAsync(TelemetryReading entity, CancellationToken cancellationToken = default) { await _dbContext.TelemetryReadings.AddAsync(entity, cancellationToken); await _dbContext.SaveChangesAsync(cancellationToken); }
    public async Task UpdateAsync(TelemetryReading entity, CancellationToken cancellationToken = default) { _dbContext.TelemetryReadings.Update(entity); await _dbContext.SaveChangesAsync(cancellationToken); }
}
