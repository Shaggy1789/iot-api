using Microsoft.EntityFrameworkCore;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Domain.Entities;
using SIGMA_TI_API.Infrastructure.Data;

namespace SIGMA_TI_API.Infrastructure.Repositories;

public class ActuatorRepository : IActuatorRepository
{
    private readonly SigmaTiDbContext _dbContext;
    public ActuatorRepository(SigmaTiDbContext dbContext) { _dbContext = dbContext; }
    public async Task<IEnumerable<Actuator>> GetAllAsync(CancellationToken cancellationToken = default) => await _dbContext.Actuators.ToListAsync(cancellationToken);
    public async Task<Device?> GetDeviceByIdAsync(int deviceId, CancellationToken cancellationToken = default)
        => await _dbContext.Devices.FindAsync(new object[] { deviceId }, cancellationToken);
    public async Task<Actuator?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => await _dbContext.Actuators.FindAsync(new object[] { id }, cancellationToken);
    public async Task AddAsync(Actuator entity, CancellationToken cancellationToken = default) { await _dbContext.Actuators.AddAsync(entity, cancellationToken); await _dbContext.SaveChangesAsync(cancellationToken); }
    public async Task UpdateAsync(Actuator entity, CancellationToken cancellationToken = default) { _dbContext.Actuators.Update(entity); await _dbContext.SaveChangesAsync(cancellationToken); }
}
