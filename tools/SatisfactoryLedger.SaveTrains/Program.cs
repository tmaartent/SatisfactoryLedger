using System.Globalization;
using SatisfactoryLedger.SaveTrains;

if (args.Length != 1 || !File.Exists(args[0]))
{
    Console.Error.WriteLine("""
        Lists a save's trains, each beside the sign nearest any of its vehicles (its first line), and the vehicles in no
        train: to check a test world built by sign against the game. A train named other than its sign's text, alone or
        followed by a number, is marked "named apart from its sign".

          SatisfactoryLedger.SaveTrains <save file>

        It only reads the save: SatisfactorySaveNet can't write one, so a train is named or moved in the game.
        """);
    return 1;
}

var save = SaveContents.Read(args[0]);
var signs = save.Signs();
var trains = save.Trains();

Console.WriteLine($"{trains.Count} trains, {signs.Count} signs");
foreach (var train in trains.OrderBy(train => train.Name, StringComparer.Ordinal))
{
    if (train.Vehicles.Count == 0)
    {
        Console.WriteLine($"  {Named(train.Name),-16} no vehicles");
        continue;
    }

    var nearest = signs.MinBy(train.MetresTo);
    var sign = nearest is null ? "no sign" : $"\"{nearest.Text}\" {Metres(train.MetresTo(nearest))}";
    var apart = nearest is not null && !NamedAfter(train.Name, nearest.Text) ? "  named apart from its sign" : "";
    Console.WriteLine($"  {Named(train.Name),-16} {train.Vehicles.Count,2} vehicles at {train.Vehicles[0],-16} {sign}{apart}");
}

foreach (var vehicle in save.VehiclesInNoTrain())
{
    Console.WriteLine($"Vehicle in no train at {vehicle}");
}

return 0;

static bool NamedAfter(string train, string sign) =>
    train.Equals(sign, StringComparison.OrdinalIgnoreCase)
    || train.StartsWith(sign + " ", StringComparison.OrdinalIgnoreCase);

static string Named(string name) => name.Length > 0 ? name : "(no name)";

static string Metres(double metres) => string.Create(CultureInfo.InvariantCulture, $"{metres:F0} m");
