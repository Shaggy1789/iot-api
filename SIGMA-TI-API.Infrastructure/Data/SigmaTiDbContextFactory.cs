using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SIGMA_TI_API.Infrastructure.Data;

/// <summary>
/// Design-time factory used only by the EF Core tooling (dotnet ef migrations ...)
/// to build a context without starting the application host.
/// The connection string below is a placeholder: migrations are scaffolded from the
/// model, never executed against a real database by the tooling.
/// </summary>
public class SigmaTiDbContextFactory : IDesignTimeDbContextFactory<SigmaTiDbContext>
{
    private const string DesignTimeConnectionString =
        "Host=localhost;Port=5432;Database=sigma_ti;Username=postgres;Password=postgres";

    public SigmaTiDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<SigmaTiDbContext>();
        optionsBuilder.UseNpgsql(DesignTimeConnectionString);

        return new SigmaTiDbContext(optionsBuilder.Options);
    }
}
