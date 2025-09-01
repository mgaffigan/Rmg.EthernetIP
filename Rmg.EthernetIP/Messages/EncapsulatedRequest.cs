using System.Buffers.Binary;
using Rmg.EthernetIP.Utilities;

namespace Rmg.EthernetIP;

public abstract record EncapsulatedRequest<TResponse>(ushort Command)
    where TResponse : EncapsulatedResponse
{
    public abstract int GetPayloadLength();

    public abstract void WritePayload(Span<byte> buffer);

    public abstract TResponse ParseResponse(EncapsulatedHeader header, ReadOnlySpan<byte> payload);

    public async Task WriteAsync(Stream stream, uint sessionHandle, ulong context, CancellationToken ct)
    {
        var payloadLength = GetPayloadLength();
        var buffer = new byte[24 + payloadLength];
        BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(0, 2), Command);
        BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(2, 2), (ushort)payloadLength);
        BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(4, 4), sessionHandle);
        BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(8, 4), 0 /* frame.Status */);
        BinaryPrimitives.WriteUInt64LittleEndian(buffer.AsSpan(12, 8), context);
        BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(20, 4), 0 /* frame.Options */);
        WritePayload(buffer.AsSpan(24, payloadLength));

        await stream.WriteAsync(buffer, ct).ConfigureAwait(false);
        await stream.FlushAsync(ct).ConfigureAwait(false);
    }

    public async Task<TResponse> ReadResponseAsync(Stream stream, ulong context, CancellationToken ct)
    {
        var buf = new byte[24];
        await stream.ReadExactAsync(buf, ct).ConfigureAwait(false);
        var header = EncapsulatedHeader.Parse(buf);

        if (header.PayloadLength > 0xffff)
        {
            throw new InvalidDataException($"Payload length {header.PayloadLength} is unreasonably large.");
        }

        // Have to read payload before throwing, to keep the stream in sync.
        if (header.PayloadLength > buf.Length) buf = new byte[header.PayloadLength];
        var payload = buf.AsMemory(0, (int)header.PayloadLength);
        await stream.ReadExactAsync(payload, ct).ConfigureAwait(false);

        // Validate header
        if (header.Context != context)
        {
            throw new InvalidOperationException($"Expected response context {context:X16}, got {header.Context:X16}");
        }

        return ParseResponse(header, payload.Span);
    }

    public async Task<TResponse> TransceiveAsync(Stream stream, uint sessionHandle, ulong context, CancellationToken ct)
    {
        await WriteAsync(stream, sessionHandle, context, ct).ConfigureAwait(false);
        return await ReadResponseAsync(stream, context, ct).ConfigureAwait(false);
    }
}

public abstract record EncapsulatedResponse()
{
}

public sealed record EmptyEncapsulatedResponse() : EncapsulatedResponse();

public abstract record ConstantEncapsulatedRequest<TResponse>(ushort Command, byte[] Payload)
    : EncapsulatedRequest<TResponse>(Command)
    where TResponse : EncapsulatedResponse
{
    public override int GetPayloadLength() => Payload.Length;
    public override void WritePayload(Span<byte> buffer) => Payload.CopyTo(buffer);
}