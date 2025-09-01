using System.Buffers.Binary;

namespace Rmg.EthernetIP;

public readonly struct EncapsulatedHeader
{
    public ushort Command { get; init; }
    public uint Status { get; init; }
    public uint Options { get; init; }
    public uint SessionHandle { get; init; }
    public ulong Context { get; init; }
    public uint PayloadLength { get; init; }

    public static EncapsulatedHeader Parse(ReadOnlySpan<byte> header)
    {
        if (header.Length < 24) throw new ArgumentException("Header must be at least 24 bytes.", nameof(header));
        return new EncapsulatedHeader
        {
            Command = BinaryPrimitives.ReadUInt16LittleEndian(header.Slice(0, 2)),
            PayloadLength = BinaryPrimitives.ReadUInt16LittleEndian(header.Slice(2, 2)),
            SessionHandle = BinaryPrimitives.ReadUInt32LittleEndian(header.Slice(4, 4)),
            Status = BinaryPrimitives.ReadUInt32LittleEndian(header.Slice(8, 4)),
            Context = BinaryPrimitives.ReadUInt64LittleEndian(header.Slice(12, 8)),
            Options = BinaryPrimitives.ReadUInt32LittleEndian(header.Slice(20, 4)),
        };
    }
}