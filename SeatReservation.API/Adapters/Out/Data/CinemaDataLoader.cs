using SeatReservation.API.Core.Models;
using SeatReservation.API.Core.Models.Entity;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SeatReservation.API.Adapters.Out.Data;

public sealed class CinemaDataLoader
{
    private sealed class SeedData
    {
        public List<SeatType> SeatTypes { get; set; } = [];
        public List<SeatLayout> Seats { get; set; } = [];
    }

    public List<SeatType> SeatTypes { get; }
    public List<SeatLayout> Seats { get; }

    public CinemaDataLoader(IHostEnvironment env)
    {
        var path = Path.Combine(env.ContentRootPath, "data.json");
        var json = File.ReadAllText(path);

        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        var data = JsonSerializer.Deserialize<SeedData>(json, options)
            ?? throw new InvalidOperationException($"Không thể đọc dữ liệu từ {path}.");

        SeatTypes = data.SeatTypes;
        Seats = data.Seats;
    }
}