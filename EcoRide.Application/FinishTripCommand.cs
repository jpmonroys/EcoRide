namespace EcoRide.Application;

public sealed record FinishTripCommand(Guid TripId, double Latitude, double Longitude, double? BatteryPercentage);
