using System.Buffers.Binary;

namespace SatisfactoryLedger.MapExtractor;

internal static class UsmapPatcher
{
    private const ushort Magic = 0x30C4;
    private const byte LatestSupportedVersion = 1;

    private const byte OptionalProperty = 28;
    private const byte StrProperty = 10;
    private const byte StructProperty = 9;
    private const byte ArrayProperty = 8;
    private const byte MapProperty = 24;
    private const byte SetProperty = 25;
    private const byte EnumProperty = 26;
    private const byte AnsiStrProperty = 30;
    private const byte LastKnownProperty = AnsiStrProperty;

    private const int NameIndexBytes = 4;
    private const int GuidBytes = 16;
    private const int PackageFileVersionsBytes = 8;
    private const int CustomVersionBytes = GuidBytes + 4;
    private const int NetChangelistBytes = 4;
    private const int CompressedAndDecompressedSizeBytes = 8;
    private const int StructNameAndSuperStructBytes = 2 * NameIndexBytes;
    private const int PropertyCountBytes = 2;
    private const int IndexArrayDimensionAndNameBytes = 2 + 1 + NameIndexBytes;

    public sealed record Result(byte[] Usmap, int OptionalsRewritten);

    public static Result Patch(byte[] usmap)
    {
        byte[] patched = [.. usmap];
        var reader = new Reader(patched);

        if (reader.UInt16() != Magic)
        {
            throw new InvalidDataException("This is not a type map (.usmap): the magic number is wrong");
        }

        byte version = reader.Byte();
        if (version > LatestSupportedVersion)
        {
            throw new NotSupportedException($"Type map version {version} is not supported, only up to {LatestSupportedVersion}");
        }

        if (version >= 1 && reader.Int32() != 0)
        {
            reader.Skip(PackageFileVersionsBytes);
            reader.Skip(reader.Int32() * CustomVersionBytes);
            reader.Skip(NetChangelistBytes);
        }

        byte compression = reader.Byte();
        if (compression != 0)
        {
            throw new NotSupportedException($"A compressed type map (method {compression}) is not supported");
        }

        reader.Skip(CompressedAndDecompressedSizeBytes);

        uint names = reader.UInt32();
        for (uint i = 0; i < names; i++)
        {
            reader.Skip(reader.Byte());
        }

        uint enums = reader.UInt32();
        for (uint i = 0; i < enums; i++)
        {
            reader.Skip(NameIndexBytes);
            reader.Skip(reader.Byte() * NameIndexBytes);
        }

        int rewritten = 0;
        uint structs = reader.UInt32();
        for (uint i = 0; i < structs; i++)
        {
            reader.Skip(StructNameAndSuperStructBytes);
            reader.Skip(PropertyCountBytes);
            ushort serialized = reader.UInt16();
            for (int p = 0; p < serialized; p++)
            {
                reader.Skip(IndexArrayDimensionAndNameBytes);
                rewritten += PatchType(reader, patched);
            }
        }

        return new Result(patched, rewritten);
    }

    private static int PatchType(Reader reader, byte[] patched)
    {
        int at = reader.Position;
        byte type = reader.Byte();
        switch (type)
        {
            case OptionalProperty:
                patched[at] = StrProperty;
                return 1;
            case EnumProperty:
                int inner = PatchType(reader, patched);
                reader.Skip(NameIndexBytes);
                return inner;
            case StructProperty:
                reader.Skip(NameIndexBytes);
                return 0;
            case ArrayProperty or SetProperty:
                return PatchType(reader, patched);
            case MapProperty:
                return PatchType(reader, patched) + PatchType(reader, patched);
            case > LastKnownProperty:
                throw new InvalidDataException($"Unknown property type {type} at byte {at}");
            default:
                return 0;
        }
    }

    private sealed class Reader(byte[] bytes)
    {
        public int Position { get; private set; }

        public byte Byte() => bytes[Position++];

        public ushort UInt16() => Read(2, span => BinaryPrimitives.ReadUInt16LittleEndian(span));

        public int Int32() => Read(4, span => BinaryPrimitives.ReadInt32LittleEndian(span));

        public uint UInt32() => Read(4, span => BinaryPrimitives.ReadUInt32LittleEndian(span));

        public void Skip(int count)
        {
            if (count < 0 || Position + count > bytes.Length)
            {
                throw new InvalidDataException("The type map ends too early");
            }

            Position += count;
        }

        private T Read<T>(int size, ReadSpan<T> read)
        {
            if (Position + size > bytes.Length)
            {
                throw new InvalidDataException("The type map ends too early");
            }

            T value = read(bytes.AsSpan(Position, size));
            Position += size;
            return value;
        }
    }

    private delegate T ReadSpan<out T>(ReadOnlySpan<byte> span);
}
