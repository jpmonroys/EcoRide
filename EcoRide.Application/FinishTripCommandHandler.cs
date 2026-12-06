using EcoRide.Domain;

namespace EcoRide.Application;

public sealed class FinishTripCommandHandler(ITripWriteRepository repository)
{
    public async Task<Trip?> HandleAsync(FinishTripCommand command, CancellationToken cancellationToken = default)
    {
        if (command.BatteryPercentage is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(command.BatteryPercentage), "Battery percentage must be between 0 and 100.");

        var trip = await repository.FindAsync(command.TripId, cancellationToken);
        if (trip is null) return null;

        trip.Finish(new Location(command.Latitude, command.Longitude));
        await repository.SaveChangesAsync(cancellationToken);
        return trip;
    }
}
