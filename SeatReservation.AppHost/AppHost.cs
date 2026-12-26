var builder = DistributedApplication.CreateBuilder(args);

//builder.AddProject<Projects.SeatReservation_API>("seatreservation-api");

builder.Build().Run();
