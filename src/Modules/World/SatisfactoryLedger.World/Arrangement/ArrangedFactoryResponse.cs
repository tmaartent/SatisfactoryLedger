namespace SatisfactoryLedger.World.Arrangement;

internal sealed record ArrangedFactoryResponse(Guid FactoryId, string? Name, WorldRectangle Now, WorldRectangle? Proposed);
