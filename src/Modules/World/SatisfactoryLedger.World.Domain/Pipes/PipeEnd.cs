namespace SatisfactoryLedger.World.Domain.Pipes;

/// <summary>A building at the end of a pipe (#133): a machine, extractor, generator or station that puts fluid in or takes it out.</summary>
/// <param name="IsStation">A station or freight platform: on a network with nothing else, the network is unconnected.</param>
public sealed record PipeEnd(BuildableId Building, BuildableId Pipe, bool IsStation);
