
using System.Buffers.Binary;

namespace Rmg.EthernetIP.CipMessages;

public abstract record MessageRouterRequest<TResponse>(byte Service, CipPath RequestPath)
    where TResponse : MessageRouterResponse
{
    protected abstract int GetPayloadLength();
    protected abstract void WritePayload(Span<byte> buffer);

    public int GetLength() => 2 + RequestPath.GetLength() + GetPayloadLength();
    public void Write(Span<byte> buffer)
    {
        buffer[0] = Service;
        var pathLen = RequestPath.GetLength();
        buffer[1] = (byte)(pathLen / 2);
        RequestPath.Write(buffer.Slice(2));
        WritePayload(buffer.Slice(2 + pathLen));
    }

    public TResponse ParseResponse(ReadOnlySpan<byte> buffer)
    {
        var additionalStatusCount = buffer[3];
        var additionalStatuses = new ushort[additionalStatusCount];
        for (int i = 0; i < additionalStatusCount; i++)
        {
            additionalStatuses[i] = BinaryPrimitives.ReadUInt16LittleEndian(buffer.Slice(4 + i * 2, 2));
        }
        var header = new MessageRouterResponseHeader(buffer[0], buffer[1], buffer[2], additionalStatuses);
        var payload = buffer.Slice(4 + additionalStatusCount * 2);
        return ParseInternal(header, payload);
    }

    protected abstract TResponse ParseInternal(MessageRouterResponseHeader header, ReadOnlySpan<byte> payload);
}

public abstract record MessageRouterResponse();

public record struct MessageRouterResponseHeader(byte ReplyService, byte Reserved1, byte Status, IReadOnlyList<ushort> AdditionalStatuses);
