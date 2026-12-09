namespace SatisfactoryLedger.World.Domain.Rails;

public sealed class RailLayout
{
    public RailLayout(IReadOnlyCollection<Track> tracks, IReadOnlyCollection<TrackJoin> joins)
    {
        Tracks = tracks;
        Networks = NetworksOf(tracks, joins);
    }

    public IReadOnlyCollection<Track> Tracks { get; }

    public IReadOnlyList<RailNetwork> Networks { get; }

    private static List<RailNetwork> NetworksOf(IReadOnlyCollection<Track> tracks, IReadOnlyCollection<TrackJoin> joins)
    {
        ILookup<BuildableId, BuildableId> joined = joins
            .SelectMany(join => new[] { (From: join.A.Track, To: join.B.Track), (From: join.B.Track, To: join.A.Track) })
            .ToLookup(join => join.From, join => join.To);
        Dictionary<BuildableId, Track> byId = tracks.ToDictionary(track => track.Id);
        HashSet<BuildableId> placed = [];
        List<RailNetwork> networks = [];
        foreach (Track start in tracks.Where(track => !placed.Contains(track.Id)))
        {
            List<BuildableId> network = [start.Id];
            placed.Add(start.Id);
            for (int next = 0; next < network.Count; next++)
            {
                network.AddRange(joined[network[next]].Where(byId.ContainsKey).Where(placed.Add));
            }

            networks.Add(new RailNetwork([.. network.Select(id => byId[id]).OrderBy(track => track.Id.Id, StringComparer.Ordinal)]));
        }

        return
        [
            .. networks
                .OrderByDescending(network => network.Tracks.Count)
                .ThenBy(network => network.Tracks[0].Id.Id, StringComparer.Ordinal),
        ];
    }
}
