using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace EcoRide.FleetAnalytics;

/// <summary>Current operational state is stored independently from append-only telemetry.</summary>
public sealed class VehicleStatusDocument
{
    [BsonId]
    public string VehicleId { get; set; } = string.Empty;
    public bool Locked { get; set; }
    public string? LockReason { get; set; }
    public DateTimeOffset? LockedAt { get; set; }
}
