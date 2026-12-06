
using System.Text.Json;
using Microsoft.SemanticKernel;

namespace EcoRide.FleetAnalytics;

public sealed class MaintenanceDiagnosisService(Kernel kernel)
{
    public async Task<string> DiagnoseAsync(
        IReadOnlyCollection<TelemetryDocument> records,
        CancellationToken cancellationToken)
    {
        var telemetryJson = JsonSerializer.Serialize(records.Select(x => new
        {
            x.VehicleId,
            x.BatteryPercentage,
            x.GForce,
            x.CapturedAt
        }));

        var promptFunction = kernel.Plugins.GetFunction(
            "TelemetryMaintenance",
            "build_maintenance_prompt");

        var promptResult = await kernel.InvokeAsync(
            promptFunction,
            new KernelArguments
            {
                ["telemetryJson"] = telemetryJson
            },
            cancellationToken);

        var prompt = promptResult.GetValue<string>()
            ?? throw new InvalidOperationException(
                "Could not build AI prompt.");

        var response = await kernel.InvokePromptAsync(
            prompt,
            cancellationToken: cancellationToken);

        return response.ToString();
    }
}
