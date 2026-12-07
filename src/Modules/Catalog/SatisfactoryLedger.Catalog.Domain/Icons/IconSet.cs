namespace SatisfactoryLedger.Catalog.Domain.Icons;

public sealed class IconSet
{
    private const string BuildingPrefix = "Build_";
    private const string DescriptorPrefix = "Desc_";

    private IconSet(string gameVersion)
    {
        GameVersion = gameVersion;
    }

    public static IconSet Create(string gameVersion, IReadOnlyList<Icon> icons)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(gameVersion);
        ArgumentNullException.ThrowIfNull(icons);
        if (icons.Any(icon => string.IsNullOrWhiteSpace(icon.ClassName) || icon.Image.Length == 0))
        {
            throw new ArgumentException("Every icon needs a descriptor and an image.", nameof(icons));
        }

        if (icons.Select(icon => icon.ClassName).Distinct(StringComparer.Ordinal).Count() != icons.Count)
        {
            throw new ArgumentException("An icon set holds each descriptor's icon once.", nameof(icons));
        }

        return new IconSet(gameVersion.Trim()) { Icons = icons };
    }

    public string GameVersion { get; }

    public IReadOnlyList<Icon> Icons { get; private init; } = [];

    public static string DescriptorOf(string className)
    {
        ArgumentNullException.ThrowIfNull(className);
        return className.StartsWith(BuildingPrefix, StringComparison.Ordinal)
            ? DescriptorPrefix + className[BuildingPrefix.Length..]
            : className;
    }
}
