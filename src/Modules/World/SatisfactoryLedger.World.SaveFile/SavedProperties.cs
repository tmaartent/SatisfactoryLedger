using SatisfactoryLedger.World.Domain;

using SatisfactorySaveNet.Abstracts.Model;
using SatisfactorySaveNet.Abstracts.Model.Properties;
using SatisfactorySaveNet.Abstracts.Model.Typed;

using PointInMetres = SatisfactoryLedger.World.Domain.Rails.PointInMetres;

namespace SatisfactoryLedger.World.SaveFile;

internal static class SavedProperties
{
    public static string? ObjectPath(ComponentObject saved, string name) =>
        saved.Properties.OfType<ObjectProperty>().FirstOrDefault(property => property.Name == name)?.Value.PathName;

    public static string? LinkedPath(ComponentObject saved, string name) =>
        ObjectPath(saved, name) is { Length: > 0 } path ? path : null;

    public static string ShortName(string path) => path[(path.LastIndexOf('.') + 1)..];

    public static string TextIn(ComponentObject saved, string name) =>
        saved.Properties.FirstOrDefault(property => property.Name == name) switch
        {
            StrProperty text => text.Value,
            TextProperty { TableId: not null } => "",
            TextProperty text => text.Value ?? text.SourceText?.Value ?? text.TextKey ?? "",
            _ => "",
        };

    public static string? EnumIn(IEnumerable<Property> properties, string name)
    {
        string? saved = properties.FirstOrDefault(property => property.Name == name) switch
        {
            EnumProperty value => value.Value,
            ByteProperty value => value.StringData,
            _ => null,
        };
        return string.IsNullOrEmpty(saved) ? null : saved[(saved.LastIndexOf(':') + 1)..];
    }

    public static IEnumerable<ArrayProperties> StructsIn(IEnumerable<Property> properties, string name) =>
        properties.OfType<ArrayProperty>().FirstOrDefault(property => property.Name == name)?.Property is ArrayStructProperty array
            ? array.Values.OfType<ArrayProperties>()
            : [];

    public static bool HasPowerLine(ActorObject actor, Dictionary<string, ComponentObject> byPath) =>
        actor.Components
            .Select(reference => byPath.GetValueOrDefault(reference.PathName))
            .OfType<ComponentObject>()
            .Where(component => ShortName(component.TypePath) == "FGPowerConnectionComponent")
            .Any(component => component.Properties.OfType<ArrayProperty>().FirstOrDefault(property => property.Name == "mWires")?.Property
                is ArrayObjectProperty { Values.Count: > 0 });

    public static BuildableId? JoinedTo(string port, Dictionary<string, ComponentObject> byPath) =>
        byPath.GetValueOrDefault(port) is { } saved && LinkedPath(saved, "mConnectedComponent") is { } joined
            ? BuildableId.Of(joined[..joined.LastIndexOf('.')])
            : null;

    public static PointInMetres PlaceOf(ActorObject actor) =>
        PointInMetres.OfCentimetres(actor.Position.X, actor.Position.Y, actor.Position.Z);

    public static Dictionary<string, decimal> ItemsIn(ComponentObject? component, bool litres = false)
    {
        Dictionary<string, decimal> stock = new(StringComparer.Ordinal);
        var stacks = component?.Properties.OfType<ArrayProperty>().FirstOrDefault(property => property.Name == "mInventoryStacks")?.Property
            as ArrayStructProperty;

        foreach (ArrayProperties stack in stacks?.Values.OfType<ArrayProperties>() ?? [])
        {
            if (stack.Values.OfType<StructProperty>().FirstOrDefault(property => property.Name == "Item")?.Value is InventoryItem { ItemType.Length: > 0 } item
                && item.ExtraProperty is IntProperty { Value: > 0 } count)
            {
                string itemId = ShortName(item.ItemType);
                stock[itemId] = stock.GetValueOrDefault(itemId) + (litres ? count.Value / 1000m : count.Value);
            }
        }

        return stock;
    }

    public static List<SavedCurvePoint>? CurveOf(ActorObject actor, string property = "mSplineData")
    {
        if (actor.Properties.OfType<ArrayProperty>().FirstOrDefault(saved => saved.Name == property)?.Property is not ArrayStructProperty spline)
        {
            return null;
        }

        SavedPosition Vector(ArrayProperties point, string name) =>
            point.Values.OfType<StructProperty>().FirstOrDefault(property => property.Name == name)?.Value is VectorD { Value: var v }
                ? Rotate(actor.Rotation, new SavedPosition(v.X, v.Y, v.Z))
                : new SavedPosition(0, 0, 0);

        return
        [
            .. spline.Values.OfType<ArrayProperties>().Select(point =>
            {
                SavedPosition local = Vector(point, "Location");
                return new SavedCurvePoint(
                    new SavedPosition(actor.Position.X + local.X, actor.Position.Y + local.Y, actor.Position.Z + local.Z),
                    Vector(point, "ArriveTangent"),
                    Vector(point, "LeaveTangent"));
            })
        ];
    }

    public static SavedPosition Rotate(SatisfactorySaveNet.Abstracts.Maths.Vector.Vector4 q, SavedPosition v)
    {
        (double x, double y, double z, double w) = (q.X, q.Y, q.Z, q.W);
        (double cx, double cy, double cz) = (y * v.Z - z * v.Y, z * v.X - x * v.Z, x * v.Y - y * v.X);
        (double ccx, double ccy, double ccz) = (y * cz - z * cy, z * cx - x * cz, x * cy - y * cx);
        return new SavedPosition(v.X + 2 * (w * cx + ccx), v.Y + 2 * (w * cy + ccy), v.Z + 2 * (w * cz + ccz));
    }
}
