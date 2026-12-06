namespace EcoRide.Domain;

/// <summary>Aggregate root for the lifecycle and invariants of a scooter trip.</summary>
public sealed class Trip
{
    // EF Core uses the private constructor when materializing an aggregate.
    private Trip() { }

    internal Trip(Guid id, string vehicleId, Location origin)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(vehicleId);
        ArgumentNullException.ThrowIfNull(origin);
        if (id == Guid.Empty) throw new ArgumentException("Trip id cannot be empty.", nameof(id));

        Id = id;
        VehicleId = vehicleId.Trim();
        Origin = origin;
        Status = TripStatus.Draft;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public Guid Id { get; private set; }
    public string VehicleId { get; private set; } = string.Empty;
    public Location Origin { get; private set; } = null!;
    public Location? Destination { get; private set; }
    public TripStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? StartedAt { get; private set; }
    public DateTimeOffset? FinishedAt { get; private set; }

    public void Start()
    {
        EnsureStatus(TripStatus.Draft, "Only draft trips can be started.");
        Status = TripStatus.Started;
        StartedAt = DateTimeOffset.UtcNow;
    }

    public void Finish(Location destination)
    {
        ArgumentNullException.ThrowIfNull(destination);
        EnsureStatus(TripStatus.Started, "Only started trips can be finished.");
        Destination = destination;
        Status = TripStatus.Finished;
        FinishedAt = DateTimeOffset.UtcNow;
    }

    public void Cancel()
    {
        if (Status is not (TripStatus.Draft or TripStatus.Started))
            throw new InvalidOperationException("Only draft or started trips can be cancelled.");
        Status = TripStatus.Cancelled;
    }

    private void EnsureStatus(TripStatus expected, string message)
    {
        if (Status != expected) throw new InvalidOperationException(message);
    }
}
