using System.Globalization;
using System.Text.RegularExpressions;

using SatisfactoryLedger.Catalog.Domain;
using SatisfactoryLedger.Catalog.Domain.GameObjects;

namespace SatisfactoryLedger.Catalog.GameData.Translator;

internal static partial class ClearanceDataParser
{
    public static List<ClearanceBox> Parse(string clearanceData)
    {
        List<ClearanceBox> boxes = [];
        foreach (string box in TopLevelParts(clearanceData))
        {
            if (!box.Contains("IsValid=True", StringComparison.Ordinal))
            {
                continue;
            }

            Match min = MinCorner().Match(box);
            Match max = MaxCorner().Match(box);
            Match translation = TranslationOf().Match(box);
            Match rotation = RotationOf().Match(box);
            if (!min.Success || !max.Success)
            {
                throw new FormatException($"A clearance box without a Min or Max corner: {box}");
            }

            (double dx, double dy) = translation.Success ? (Number(translation, "x"), Number(translation, "y")) : (0, 0);
            (double X, double Y, double Z, double W) turn = rotation.Success
                ? (Number(rotation, "x"), Number(rotation, "y"), Number(rotation, "z"), Number(rotation, "w"))
                : (0, 0, 0, 1);

            (double X, double Y)[] corners =
            [
                .. from x in new[] { Number(min, "x"), Number(max, "x") }
                   from y in new[] { Number(min, "y"), Number(max, "y") }
                   from z in new[] { Number(min, "z"), Number(max, "z") }
                   let turned = TurnByQuaternion(turn, (x, y, z))
                   select (turned.X + dx, turned.Y + dy),
            ];

            boxes.Add(new ClearanceBox(
                RoundedToHundredthOfACentimetre(corners.Min(corner => corner.X)), RoundedToHundredthOfACentimetre(corners.Min(corner => corner.Y)),
                RoundedToHundredthOfACentimetre(corners.Max(corner => corner.X)), RoundedToHundredthOfACentimetre(corners.Max(corner => corner.Y)),
                Soft: box.Contains("Type=CT_Soft", StringComparison.Ordinal))
            {
                Volume = new ClearanceVolume(
                    AsWritten(min, "x"), AsWritten(min, "y"), AsWritten(min, "z"), AsWritten(max, "x"), AsWritten(max, "y"), AsWritten(max, "z"),
                    rotation.Success ? AsWritten(rotation, "x") : 0, rotation.Success ? AsWritten(rotation, "y") : 0,
                    rotation.Success ? AsWritten(rotation, "z") : 0, rotation.Success ? AsWritten(rotation, "w") : 1,
                    translation.Success ? AsWritten(translation, "x") : 0, translation.Success ? AsWritten(translation, "y") : 0,
                    translation.Success ? AsWritten(translation, "z") : 0),
            });
        }

        return boxes;
    }

    private static IEnumerable<string> TopLevelParts(string text)
    {
        string inner = text.Trim();
        if (inner.StartsWith('(') && inner.EndsWith(')'))
        {
            inner = inner[1..^1]; 
        }

        int depth = 0, start = 0;
        for (int i = 0; i < inner.Length; i++)
        {
            depth += inner[i] switch { '(' => 1, ')' => -1, _ => 0 };
            if (inner[i] == ',' && depth == 0)
            {
                yield return inner[start..i];
                start = i + 1;
            }
        }

        if (start < inner.Length)
        {
            yield return inner[start..];
        }
    }

    private static (double X, double Y, double Z) TurnByQuaternion((double X, double Y, double Z, double W) q, (double X, double Y, double Z) v)
    {
        (double X, double Y, double Z) c = ((q.Y * v.Z) - (q.Z * v.Y), (q.Z * v.X) - (q.X * v.Z), (q.X * v.Y) - (q.Y * v.X));
        (double X, double Y, double Z) cc = ((q.Y * c.Z) - (q.Z * c.Y), (q.Z * c.X) - (q.X * c.Z), (q.X * c.Y) - (q.Y * c.X));
        return (v.X + (2 * q.W * c.X) + (2 * cc.X), v.Y + (2 * q.W * c.Y) + (2 * cc.Y), v.Z + (2 * q.W * c.Z) + (2 * cc.Z));
    }

    private static decimal AsWritten(Match match, string group) =>
        decimal.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture) / 1.000000000000000000000000000000000m;

    private static double Number(Match match, string group) => double.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture);

    private static decimal RoundedToHundredthOfACentimetre(double value) => Math.Round((decimal)value, 2);

    private const string Xyz = @"\(X=(?<x>-?[\d.]+),Y=(?<y>-?[\d.]+),Z=(?<z>-?[\d.]+)";

    [GeneratedRegex(@"Min=" + Xyz)]
    private static partial Regex MinCorner();

    [GeneratedRegex(@"Max=" + Xyz)]
    private static partial Regex MaxCorner();

    [GeneratedRegex(@"Translation=" + Xyz)]
    private static partial Regex TranslationOf();

    [GeneratedRegex(@"Rotation=" + Xyz + @",W=(?<w>-?[\d.]+)")]
    private static partial Regex RotationOf();
}
