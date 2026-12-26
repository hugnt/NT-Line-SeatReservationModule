using Asp.Versioning;
using Asp.Versioning.Builder;

namespace SeatReservation.API.Adapters.In.Endpoints;

public static class ApiVersions
{
    public const string V1Segment = "v1";
    public const string V2Segment = "v2";

    public static readonly ApiVersion V1 = new(1, 0);
    public static readonly ApiVersion V2 = new(2, 0);

    public static ApiVersion Default => V2;

    public static readonly IReadOnlyList<(ApiVersion Version, string Segment, bool IsDeprecated)> All =
    [
        (V1, V1Segment, true),
        (V2, V2Segment, false),
    ];

    public static string ToSegment(this ApiVersion version) => $"v{version.MajorVersion}";

    public static ApiVersionSet BuildVersionSet(IEndpointRouteBuilder app)
    {
        var builder = app.NewApiVersionSet();

        foreach (var (version, _, isDeprecated) in All)
        {
            if (isDeprecated)
                builder.HasDeprecatedApiVersion(version);
            else
                builder.HasApiVersion(version);
        }

        return builder.ReportApiVersions().Build();
    }
}
