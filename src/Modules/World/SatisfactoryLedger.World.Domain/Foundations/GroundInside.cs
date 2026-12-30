using System.Numerics;

namespace SatisfactoryLedger.World.Domain.Foundations;

internal sealed class GroundInside(int squares)
{
    private const int BitsOfAWord = 64;

    private readonly ulong[] words = new ulong[(squares + BitsOfAWord - 1) / BitsOfAWord];

    public int Squares => words.Sum(BitOperations.PopCount);

    public GroundInside Empty() => new(squares);

    public bool Holds(int square) => (words[square / BitsOfAWord] & (1UL << (square % BitsOfAWord))) != 0;

    public void Add(int square) => words[square / BitsOfAWord] |= 1UL << (square % BitsOfAWord);

    public void Add(GroundInside other)
    {
        for (int word = 0; word < words.Length; word++)
        {
            words[word] |= other.words[word];
        }
    }

    public bool Meets(GroundInside other)
    {
        for (int word = 0; word < words.Length; word++)
        {
            if ((words[word] & other.words[word]) != 0)
            {
                return true;
            }
        }

        return false;
    }
}
