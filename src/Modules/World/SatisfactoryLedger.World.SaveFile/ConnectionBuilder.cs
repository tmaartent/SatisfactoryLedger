using SatisfactoryLedger.World.Domain;

namespace SatisfactoryLedger.World.SaveFile;

internal static class ConnectionBuilder
{
    public static Wiring Build(IReadOnlyCollection<Connector> connectors, IReadOnlySet<BuildableId> inWorld, IReadOnlySet<BuildableId> fluidBuffers)
    {
        Dictionary<string, Connector> byPath = connectors.ToDictionary(connector => connector.Path, StringComparer.Ordinal);
        List<Connection> directed = [];
        List<(BuildableId A, BuildableId B)> undirected = [];

        foreach (Connector one in connectors.Where(connector => connector.LinkedTo is not null))
        {
            Connector other = byPath.GetValueOrDefault(one.LinkedTo!)
                ?? throw new SaveFileException($"{one.Path} is linked to {one.LinkedTo}, which is not in the save");
            if (other.LinkedTo != one.Path)
            {
                throw new SaveFileException($"{one.Path} is linked to {other.Path}, but that link is stored on one end only");
            }

            if (string.CompareOrdinal(one.Path, other.Path) > 0 || !inWorld.Contains(one.Owner) || !inWorld.Contains(other.Owner))
            {
                continue;
            }

            switch (one.Port, other.Port)
            {
                case (Port.Out, Port.In or Port.Undirected):
                case (Port.Undirected, Port.In):
                    directed.Add(new Connection(one.Owner, other.Owner, one.Index, other.Index));
                    break;
                case (Port.In, Port.Out or Port.Undirected):
                case (Port.Undirected, Port.Out):
                    directed.Add(new Connection(other.Owner, one.Owner, other.Index, one.Index));
                    break;
                case (Port.Undirected, Port.Undirected):
                    undirected.Add((one.Owner, other.Owner));
                    break;
                default:
                    throw new SaveFileException($"{one.Path} and {other.Path} are both {one.Port.ToString().ToLowerInvariant()}puts");
            }
        }

        return Networks(directed, undirected, fluidBuffers);
    }

    private static Wiring Networks(List<Connection> directed, List<(BuildableId A, BuildableId B)> undirected, IReadOnlySet<BuildableId> fluidBuffers)
    {
        Dictionary<BuildableId, BuildableId> root = [];
        BuildableId Find(BuildableId id)
        {
            while (root.TryGetValue(id, out BuildableId? parent) && parent != id)
            {
                id = parent;
            }

            return id;
        }

        foreach ((BuildableId a, BuildableId b) in undirected)
        {
            root.TryAdd(a, a);
            root.TryAdd(b, b);
            (BuildableId ra, BuildableId rb) = (Find(a), Find(b));
            if (ra != rb)
            {
                root[ra] = rb;
            }
        }

        List<PipeNetwork> networks = [];
        Dictionary<BuildableId, BuildableId> hubOf = [];
        foreach (IGrouping<BuildableId, BuildableId> members in root.Keys.GroupBy(Find))
        {
            List<BuildableId> pipes = [.. members.OrderBy(id => id.Id, StringComparer.Ordinal)];
            BuildableId hub = PipeNetwork.HubOf(pipes[0]);
            networks.Add(new PipeNetwork(hub, pipes));
            pipes.ForEach(pipe => hubOf[pipe] = hub);
        }

        HashSet<BuildableId> fed = [.. directed.Where(connection => hubOf.ContainsKey(connection.To)).Select(connection => connection.To)];
        HashSet<BuildableId> fedHubs = [.. fed.Select(pipe => hubOf[pipe])];
        List<Connection> connections = [];
        foreach (Connection connection in directed)
        {
            if (hubOf.TryGetValue(connection.From, out BuildableId? hub) && fed.Contains(connection.From))
            {
                connections.Add(connection with { From = hub, FromPort = null });
            }
            else if (hubOf.TryGetValue(connection.From, out hub))
            {
                connections.Add(connection);
                connections.Add(new Connection(hub, connection.From));
            }
            else
            {
                connections.Add(connection);
            }
        }

        connections.AddRange(fed.Select(pipe => new Connection(pipe, hubOf[pipe])));
        connections.AddRange(networks
            .Where(network => !fedHubs.Contains(network.Hub))
            .SelectMany(network => network.Pipes.Where(fluidBuffers.Contains).Select(buffer => new Connection(buffer, network.Hub))));

        return new Wiring([.. connections.Distinct()], networks, [.. undirected.Distinct()]);
    }
}