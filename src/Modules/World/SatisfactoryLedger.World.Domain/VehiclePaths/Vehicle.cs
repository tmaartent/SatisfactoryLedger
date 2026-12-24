using System.Text.RegularExpressions;

namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public sealed partial record Vehicle(BuildableId Id, VehicleType Type, string Name, IReadOnlyList<BuildableId> Stops)
{
    public string? Error { get; init; }

    public ItemId? Fuel { get; init; }

    public SavedPlace? SavedPlace { get; init; }

    public bool CarriesFluid => Type is VehicleType.FluidTruck;

    public string? ErrorWording => Error switch
    {
        null => null,
        "StationUnreachable" => "Unable to reach station",
        "NoFuel" => "Out of fuel",
        "Deadlocked" => "Vehicle has spent too long waiting for a junction",
        _ => WordStart().Replace(Error, " $0").ToLowerInvariant() is var words ? char.ToUpperInvariant(words[0]) + words[1..] : null,
    };

    public bool StopsAt(TruckStation station)
    {
        ArgumentNullException.ThrowIfNull(station);
        return Stops.Contains(station.DockingNode);
    }

    [GeneratedRegex("(?<!^)[A-Z]")]
    private static partial Regex WordStart();
}
