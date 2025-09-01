using System.Buffers.Binary;
using System.Net.Sockets;

namespace Rmg.EthernetIP.Messages;

public record Class1Message(uint ConnectionID, uint SequenceNumber, ReadOnlyMemory<byte> Data)
{
    public async Task WriteAsync(UdpClient stream, CancellationToken ct)
    {
        var buf = new byte[20 + Data.Length];
        BinaryPrimitives.WriteUInt16LittleEndian(buf.AsSpan(0, 2), 2 /* Item count */);
        BinaryPrimitives.WriteUInt16LittleEndian(buf.AsSpan(2, 2), 0x8002 /* Type */);
        BinaryPrimitives.WriteUInt16LittleEndian(buf.AsSpan(4, 2), 8 /* Header Length */);
        BinaryPrimitives.WriteUInt32LittleEndian(buf.AsSpan(6, 4), ConnectionID);
        BinaryPrimitives.WriteUInt32LittleEndian(buf.AsSpan(10, 4), SequenceNumber);
        BinaryPrimitives.WriteUInt16LittleEndian(buf.AsSpan(14, 2), 0x00B1 /* Type */);
        BinaryPrimitives.WriteUInt16LittleEndian(buf.AsSpan(16, 2), (ushort)(Data.Length + 2));
        BinaryPrimitives.WriteUInt16LittleEndian(buf.AsSpan(18, 2), (ushort)SequenceNumber);
        Data.Span.CopyTo(buf.AsSpan(20));

        await stream.SendAsync(buf, ct).ConfigureAwait(false);
    }

    public static async Task<Class1Message> ReadAsync(UdpClient stream, CancellationToken ct)
    {
        var result = await stream.ReceiveAsync(ct).ConfigureAwait(false);
        var buf = result.Buffer;
        if (buf.Length < 18) throw new InvalidDataException("Packet too short for Class 1 message.");

        var itemCount = BinaryPrimitives.ReadUInt16LittleEndian(buf.AsSpan(0, 2));
        if (itemCount != 2)
        {
            throw new InvalidDataException($"Expected 2 items in Class 1 message, got {itemCount}.");
        }
        var type1 = BinaryPrimitives.ReadUInt16LittleEndian(buf.AsSpan(2, 2));
        if (type1 != 0x8002)
        {
            throw new InvalidDataException($"Expected item 1 type 0x8002 in Class 1 message, got 0x{type1:X4}.");
        }
        var length1 = BinaryPrimitives.ReadUInt16LittleEndian(buf.AsSpan(4, 2));
        if (length1 != 8)
        {
            throw new InvalidDataException($"Expected item 1 length 8 in Class 1 message, got {length1}.");
        }
        var connectionID = BinaryPrimitives.ReadUInt32LittleEndian(buf.AsSpan(6, 4));
        var sequenceNumber = BinaryPrimitives.ReadUInt32LittleEndian(buf.AsSpan(10, 4));
        var type2 = BinaryPrimitives.ReadUInt16LittleEndian(buf.AsSpan(14, 2));
        if (type2 != 0x00B1)
        {
            throw new InvalidDataException($"Expected item 2 type 0x00B1 in Class 1 message, got 0x{type2:X4}.");
        }
        var length2 = BinaryPrimitives.ReadUInt16LittleEndian(buf.AsSpan(16, 2));
        if (buf.Length < 18 + length2)
        {
            throw new InvalidDataException($"Packet too short for Class 1 message data (expected {18 + length2}, got {buf.Length}).");
        }

        // sequence2 = BinaryPrimitives.ReadUInt16LittleEndian(buf.AsSpan(18, 2));
        // discount the second sequence number
        length2 -= 2; 

        var data = buf.AsMemory(20);
        if (data.Length != length2)
        {
            throw new InvalidDataException($"Expected item 2 length {length2} in Class 1 message, got {data.Length}.");
        }
        return new Class1Message(connectionID, sequenceNumber, data);
    }

    public override string ToString()
    {
        return $"Class1Message(ConnectionID=0x{ConnectionID:X8}, SequenceNumber={SequenceNumber}, Data={Convert.ToHexString(Data.Span)})";
    }
}
