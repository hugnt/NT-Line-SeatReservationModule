using Microsoft.EntityFrameworkCore;
using SeatReservation.API.Adapters.Out.Persistence.Repositories;
using SeatReservation.API.Core.Ports.Out;

namespace SeatReservation.API.Adapters.Out.Persistence;

public static class PersistenceServiceRegistration
{
    public static IServiceCollection AddPersistence(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var dbOptions = configuration
            .GetSection(DatabaseOptions.SectionName)
            .Get<DatabaseOptions>() ?? new DatabaseOptions();

        services.Configure<DatabaseOptions>(configuration.GetSection(DatabaseOptions.SectionName));

        services.AddDbContext<SeatReservationDbContext>(options =>
            ConfigureProvider(options, dbOptions));

        services.AddScoped<ISeatTypeRepository, SeatTypeRepository>();
        services.AddScoped<ISeatRepository, SeatRepository>();
        services.AddScoped<IInvoiceRepository, InvoiceRepository>();

        return services;
    }

    public static async Task InitializeDatabaseAsync(
        this IHost app,
        CancellationToken ct = default)
    {
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<SeatReservationDbContext>();

        if (dbContext.Database.IsRelational())
            await dbContext.Database.MigrateAsync(ct);
        else
            await dbContext.Database.EnsureCreatedAsync(ct);

        await SeatReservationDbSeeder.SeedAsync(dbContext, ct);
    }

    private static void ConfigureProvider(DbContextOptionsBuilder options, DatabaseOptions dbOptions)
    {
        switch (dbOptions.Provider)
        {
            case DatabaseProvider.InMemory:
                options.UseInMemoryDatabase(dbOptions.DatabaseName);
                break;

            case DatabaseProvider.SqlServer:
                // To switch to SQL Server:
                // 1. Install NuGet package: Microsoft.EntityFrameworkCore.SqlServer
                // 2. Replace the throw below with:
                //    options.UseSqlServer(RequireConnectionString(dbOptions));
                throw new NotSupportedException(
                    "SQL Server provider is not installed. Add Microsoft.EntityFrameworkCore.SqlServer and enable options.UseSqlServer(...).");

            case DatabaseProvider.PostgreSql:
                // To switch to PostgreSQL:
                // 1. Install NuGet package: Npgsql.EntityFrameworkCore.PostgreSQL
                // 2. Replace the throw below with:
                //    options.UseNpgsql(RequireConnectionString(dbOptions));
                throw new NotSupportedException(
                    "PostgreSQL provider is not installed. Add Npgsql.EntityFrameworkCore.PostgreSQL and enable options.UseNpgsql(...).");

            case DatabaseProvider.MySql:
                // To switch to MySQL:
                // 1. Install NuGet package: Pomelo.EntityFrameworkCore.MySql
                // 2. Replace the throw below with:
                //    var conn = RequireConnectionString(dbOptions);
                //    options.UseMySql(conn, ServerVersion.AutoDetect(conn));
                throw new NotSupportedException(
                    "MySQL provider is not installed. Add Pomelo.EntityFrameworkCore.MySql and enable options.UseMySql(...).");

            default:
                throw new InvalidOperationException($"Unsupported database provider: '{dbOptions.Provider}'.");
        }
    }

    private static string RequireConnectionString(DatabaseOptions dbOptions)
        => string.IsNullOrWhiteSpace(dbOptions.ConnectionString)
            ? throw new InvalidOperationException(
                $"Database:ConnectionString must be configured when using provider '{dbOptions.Provider}'.")
            : dbOptions.ConnectionString;
}
