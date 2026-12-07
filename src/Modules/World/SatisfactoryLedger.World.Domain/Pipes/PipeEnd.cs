using SatisfactoryLedger.SharedKernel;

namespace SatisfactoryLedger.World.Domain.Pipes;

/// <summary>A building at the end of a pipe (#133): a machine, extractor, generator or station that puts fluid in or takes it out.</summary>
/// <param name="IsStation">A station or freight platform: on a network with nothing else, the network is unconnected.</param>
/// <param name="PutsIn">Fluid goes from the building into the pipe: a fluid output.</param>
/// <param name="Rate">For a fluid output, what it puts in on paper: its recipe or extraction rate at its clock.</param>
/// <param name="EndMetres">How high the pipe's end beside the building is.</param>
public sealed record PipeEnd(BuildableId Building, BuildableId Pipe, bool IsStation, bool PutsIn, Rate? Rate = null, double? EndMetres = null);
