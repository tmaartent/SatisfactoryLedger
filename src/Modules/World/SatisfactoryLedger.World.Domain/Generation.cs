using SatisfactoryLedger.SharedKernel;

namespace SatisfactoryLedger.World.Domain;

public sealed record Generation(ItemId Fuel, Rate Burns, ItemId? Supplemental, Rate SupplementalNeeded, ItemId? Byproduct, Rate Leaves);