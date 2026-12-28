using Aspire.Hosting;

namespace SeatReservation.IntegrationTests.Fixtures;

public sealed class AspireAppFixture : IAsyncLifetime
{
    public const string RedisResourceName = "redis-cache";
    public const string ApiResourceName = "dotnet-apiservice";

    private static readonly TimeSpan StartupTimeout = TimeSpan.FromSeconds(120);

    private DistributedApplication? _app;

    public DistributedApplication App => _app
        ?? throw new InvalidOperationException("Aspire DistributedApplication has not been initialized.");

    public async Task InitializeAsync()
    {
        using var cts = new CancellationTokenSource(StartupTimeout);
        var ct = cts.Token;

        var appHost = await DistributedApplicationTestingBuilder.CreateAsync<Projects.SeatReservation_AppHost>(
            ["--DISABLE_FRONTEND=true"],
            (appOptions, _) =>
            {
                appOptions.DisableDashboard = true;
            },
            ct);

        _app = await appHost.BuildAsync(ct);
        await _app.StartAsync(ct);

        await _app.ResourceNotifications.WaitForResourceHealthyAsync(RedisResourceName, ct);
        await _app.ResourceNotifications.WaitForResourceHealthyAsync(ApiResourceName, ct);
    }

    public HttpClient CreateApiClient()
    {
        return App.CreateHttpClient(ApiResourceName);
    }

    public async Task DisposeAsync()
    {
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }
    }
}
