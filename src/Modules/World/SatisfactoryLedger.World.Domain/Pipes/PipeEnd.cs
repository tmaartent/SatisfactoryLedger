using SatisfactoryLedger.SharedKernel;

namespace SatisfactoryLedger.World.Domain.Pipes;

/// <summary>A building at the end of a pipe (#133): a machine, extractor, generator or station that puts fluid in or takes it out.</summary>
/// <param name="IsStation">A station or freight platform: on a network with nothing else, the network is unconnected.</param>
/// <param name="PutsIn">Fluid goes from the building into the pipe: a fluid output.</param>
/// <param name="Rate">On paper, at its clock: what a fluid output puts in, or what an input takes.</param>
/// <param name="EndMetres">How high the pipe's end beside the building is.</param>
/// <param name="Fluid">The fluid it puts in or takes, when its recipe or extractor says.</param>
/// <param name="IsSecondaryOutput">A machine's output that isn't its recipe's main product, such as Heavy Oil Residue from Plastic.</param>
public sealed record PipeEnd(
    BuildableId Building,
    BuildableId Pipe,
    bool IsStation,
    bool PutsIn,
    Rate? Rate = null,
    double? EndMetres = null,
    ItemId? Fluid = null,
    bool IsSecondaryOutput = false);
