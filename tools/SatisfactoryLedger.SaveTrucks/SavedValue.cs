using System.Collections;
using System.Globalization;
using System.Reflection;
using SatisfactorySaveNet.Abstracts.Model;
using SatisfactorySaveNet.Abstracts.Model.Properties;

namespace SatisfactoryLedger.SaveTrucks;

internal static class SavedValue
{
    private static readonly HashSet<string> ParserBookkeeping = ["Name", "Index", "TypeNameNodes", "PropertyValueType", "Type", "TypeName"];

    public static string Of(object? value) => Write(value);

    public static IEnumerable<object?> ItemsOf(ArrayProperty array) =>
        array.Property.GetType().GetProperty("Values")?.GetValue(array.Property) is IEnumerable values ? values.Cast<object?>() : [];

    private static string Write(object? value) => value switch
    {
        null => "null",
        string text => $"\"{text}\"",
        TextProperty text => $"\"{text.Value ?? text.SourceText?.Value ?? text.TextKey}\"",
        SatisfactorySaveNet.Abstracts.Model.Typed.Guid guid => Convert.ToHexString([.. guid.Value.Select(character => (byte)character)]),
        ArrayProperty array => Write(ItemsOf(array)),
        IFormattable number => number.ToString(null, CultureInfo.InvariantCulture),
        bool flag => flag ? "true" : "false",
        ObjectReference reference => reference.PathName.Length > 0 ? reference.PathName : "(none)",
        IEnumerable<Property> properties => "{" + string.Join(", ", properties.Select(property => $"{property.Name}: {Write(property)}")) + "}",
        IEnumerable items => "[" + string.Join(", ", items.Cast<object?>().Select(Write)) + "]",
        _ => WriteMembers(value),
    };

    private static string WriteMembers(object value)
    {
        var members = value.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(member => member.GetIndexParameters().Length == 0 && !ParserBookkeeping.Contains(member.Name))
            .Select(member => (member.Name, Value: member.GetValue(value)))
            .ToList();
        return members.Count == 1
            ? Write(members[0].Value)
            : "{" + string.Join(", ", members.Select(member => $"{member.Name}: {Write(member.Value)}")) + "}";
    }
}
