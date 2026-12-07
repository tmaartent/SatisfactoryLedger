using System.Diagnostics.CodeAnalysis;

namespace SatisfactoryLedger.World.Domain;

public sealed class OutgoingItem
{
    internal OutgoingItem(
        ItemId item,
        double now,
        double atFullSpeed,
        double receiversNeed,
        double othersBring,
        double @short,
        double sunk,
        double cannotLeave,
        IReadOnlyList<OutgoingDestination> destinations)
    {
        Item = item;
        Now = now;
        AtFullSpeed = atFullSpeed;
        ReceiversNeed = receiversNeed;
        OthersBring = othersBring;
        Short = @short;
        Sunk = sunk;
        CannotLeave = cannotLeave;
        Destinations = destinations;
    }

    public ItemId Item { get; }

    public double Now { get; }

    public double AtFullSpeed { get; }

    public double ReceiversNeed { get; }

    public double OthersBring { get; }

    [SuppressMessage("Naming", "CA1720:Identifier contains type name", Justification = "Short is the glossary term, not the integer type.")]
    public double Short { get; }

    public double Sunk { get; }

    public double CannotLeave { get; }

    public IReadOnlyList<OutgoingDestination> Destinations { get; }
}
