namespace SatisfactoryLedger.World.Domain.Foundations;

internal sealed class JoinedPieces(int count)
{
    private readonly int[] joinedTo = [.. Enumerable.Range(0, count)];

    public int GroupOf(int piece)
    {
        while (joinedTo[piece] != piece)
        {
            joinedTo[piece] = joinedTo[joinedTo[piece]];
            piece = joinedTo[piece];
        }

        return piece;
    }

    public void Join(int one, int other) => joinedTo[GroupOf(one)] = GroupOf(other);
}
