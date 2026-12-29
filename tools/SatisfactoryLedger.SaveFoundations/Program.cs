using System.Diagnostics;
using System.Globalization;
using SatisfactorySaveNet;
using SatisfactorySaveNet.Abstracts.Extra;
using SatisfactorySaveNet.Abstracts.Model;

// Usage: SatisfactoryLedger.SaveFoundations <save file> <output.tsv>
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var watch = Stopwatch.StartNew();
using var file = File.OpenRead(args[0]);
var save = SaveFileSerializer.Instance.Deserialize(file);
var body = (BodyV8)save.Body!;
using var output = new StreamWriter(args[1]);
output.WriteLine($"#\t{save.Header.SaveVersion}\t{save.Header.BuildVersion}\t{save.Header.HeaderVersion}");

var subsystems = 0;
foreach (var actor in body.Levels.SelectMany(level => level.Objects).OfType<ActorObject>())
{
    if (actor.ExtraData is LightweightBuildableSubsystem lightweight)
    {
        subsystems++;
        output.WriteLine($"V\t{lightweight.LightWeightVersion}\t{lightweight.Objects.Count}");
        foreach (var group in lightweight.Objects)
        {
            foreach (var piece in group.Instances)
            {
                Write("L", group.ClassName, piece.Translation.X, piece.Translation.Y, piece.Translation.Z,
                    piece.Rotation.X, piece.Rotation.Y, piece.Rotation.Z, piece.Rotation.W,
                    piece.Scale.X, piece.Scale.Y, piece.Scale.Z, piece.BuildWithRecipe.PathName, piece.BlueprintProxy.PathName);
            }
        }
    }

    if (actor.TypePath.Contains("Build_", StringComparison.Ordinal))
    {
        Write("A", actor.TypePath, actor.Position.X, actor.Position.Y, actor.Position.Z,
            actor.Rotation.X, actor.Rotation.Y, actor.Rotation.Z, actor.Rotation.W,
            actor.Scale.X, actor.Scale.Y, actor.Scale.Z, "", string.Join(',', actor.Properties.Select(property => property.Name)));
    }
}

Console.WriteLine($"{Path.GetFileName(args[0])}: {subsystems} lightweight subsystem(s), {watch.Elapsed.TotalSeconds:F1} s");

void Write(string kind, string type, double x, double y, double z, double qx, double qy, double qz, double qw,
    double sx, double sy, double sz, string recipe, string proxy) =>
    output.WriteLine(string.Join('\t', kind, type[(type.LastIndexOf('.') + 1)..], $"{x:R}", $"{y:R}", $"{z:R}",
        $"{qx:R}", $"{qy:R}", $"{qz:R}", $"{qw:R}", $"{sx:R}", $"{sy:R}", $"{sz:R}",
        recipe[(recipe.LastIndexOf('.') + 1)..], proxy[(proxy.LastIndexOf('.') + 1)..]));
