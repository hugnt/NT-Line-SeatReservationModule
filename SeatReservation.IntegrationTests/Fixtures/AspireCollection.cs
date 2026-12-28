namespace SeatReservation.IntegrationTests.Fixtures;

[CollectionDefinition(Name)]
public sealed class AspireCollection : ICollectionFixture<AspireAppFixture>
{
    public const string Name = "Aspire";
}
