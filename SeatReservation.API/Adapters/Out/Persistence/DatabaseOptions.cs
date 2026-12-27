namespace SeatReservation.API.Adapters.Out.Persistence;

public enum DatabaseProvider
{
    InMemory,
    SqlServer,
    PostgreSql,
    MySql
}

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    public DatabaseProvider Provider { get; set; } = DatabaseProvider.InMemory;
    public string DatabaseName { get; set; } = "SeatReservationDb";
    public string? ConnectionString { get; set; }
}
