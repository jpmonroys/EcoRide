using EcoRide.Domain;

namespace EcoRide.Domain.Tests;

public class TripTests
{
    [Fact]
    public void Factory_creates_valid_draft_trip()
    {
        var trip = new TripBuilder().Build();
        Assert.NotEqual(Guid.Empty, trip.Id);
        Assert.Equal("scooter-abc-123", trip.VehicleId);
        Assert.Equal(TripStatus.Draft, trip.Status);
        Assert.Null(trip.StartedAt);
    }

    [Fact]
    public void Start_changes_status_and_sets_start_time()
    {
        var trip = new TripBuilder().Build();
        trip.Start();
        Assert.Equal(TripStatus.Started, trip.Status);
        Assert.NotNull(trip.StartedAt);
    }

    [Fact]
    public void Start_rejects_a_second_start()
    {
        var trip = new TripBuilder().Build();
        trip.Start();
        Assert.Throws<InvalidOperationException>(() => trip.Start());
    }

    [Fact]
    public void Finish_sets_destination_and_timestamp()
    {
        var trip = new TripBuilder().Build();
        var destination = new Location(4.711, -74.0721);
        trip.Start();
        trip.Finish(destination);
        Assert.Equal(TripStatus.Finished, trip.Status);
        Assert.Equal(destination, trip.Destination);
        Assert.NotNull(trip.FinishedAt);
    }

    [Fact]
    public void Finish_rejects_draft_trip()
    {
        var trip = new TripBuilder().Build();
        Assert.Throws<InvalidOperationException>(() => trip.Finish(new Location(4, -74)));
    }

    [Fact]
    public void Finished_trip_cannot_be_cancelled()
    {
        var trip = new TripBuilder().Build();
        trip.Start();
        trip.Finish(new Location(4, -74));
        Assert.Throws<InvalidOperationException>(() => trip.Cancel());
    }

    [Theory]
    [InlineData(91, 0)]
    [InlineData(-91, 0)]
    [InlineData(0, 181)]
    [InlineData(0, -181)]
    [InlineData(double.NaN, 0)]
    [InlineData(0, double.PositiveInfinity)]
    public void Location_rejects_invalid_coordinates(double latitude, double longitude)
        => Assert.Throws<ArgumentOutOfRangeException>(() => new Location(latitude, longitude));

    [Fact]
    public void Factory_rejects_empty_vehicle_id()
        => Assert.Throws<ArgumentException>(() => TripFactory.Create(" ", new Location(4, -74)));
}
