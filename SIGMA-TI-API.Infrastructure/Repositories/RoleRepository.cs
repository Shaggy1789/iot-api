using Microsoft.EntityFrameworkCore;
using SIGMA_TI_API.Application.Interfaces;
using SIGMA_TI_API.Domain.Entities;
using SIGMA_TI_API.Infrastructure.Data;

namespace SIGMA_TI_API.Infrastructure.Repositories;

public class RoleRepository : IRoleRepository
{
    private readonly SigmaTiDbContext _dbContext;
    public RoleRepository(SigmaTiDbContext dbContext) { _dbContext = dbContext; }
    public async Task<IEnumerable<Role>> GetAllAsync(CancellationToken cancellationToken = default) => await _dbContext.Roles.ToListAsync(cancellationToken);
    public async Task<Role?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => await _dbContext.Roles.FindAsync(new object[] { id }, cancellationToken);
    public async Task<Role?> GetByNameAsync(string name, CancellationToken cancellationToken = default) => await _dbContext.Roles.FirstOrDefaultAsync(e => e.Name == name, cancellationToken);
    public async Task AddAsync(Role entity, CancellationToken cancellationToken = default) { await _dbContext.Roles.AddAsync(entity, cancellationToken); await _dbContext.SaveChangesAsync(cancellationToken); }
    public async Task UpdateAsync(Role entity, CancellationToken cancellationToken = default) { _dbContext.Roles.Update(entity); await _dbContext.SaveChangesAsync(cancellationToken); }
    public async Task<bool> NameExistsAsync(string name, CancellationToken cancellationToken = default) => await _dbContext.Roles.AnyAsync(e => e.Name == name, cancellationToken);
}
