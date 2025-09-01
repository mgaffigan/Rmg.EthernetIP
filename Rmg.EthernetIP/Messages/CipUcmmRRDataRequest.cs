using Rmg.EthernetIP.CipMessages;
using System.Buffers.Binary;

namespace Rmg.EthernetIP.Messages;

public record CipUcmmRRDataRequest<TResponse>(MessageRouterRequest<TResponse> Message)
    : EncapsulatedRequest<CipUcmmRRDataResponse<TResponse>>(0x6f /* SendRRData */)
    where TResponse : MessageRouterResponse
{
    public override int GetPayloadLength()
    {
        // SendRRData
        //  Interface Handle (4 bytes)
        //  Timeout (2 bytes)
        // Common Packet Format
        //  Item Count (2 bytes)
        //  Address Item (Null) (4 bytes)
        //  Data Item (Unconnected Message) (4 bytes + Message length)
        return 16 + Message.GetLength();
    }

    public override void WritePayload(Span<byte> buffer)
    {
        // SendRRData
        //  Interface Handle (0 = CIP)
        BinaryPrimitives.WriteUInt32LittleEndian(buffer.Slice(0, 4), 0x0000);
        //  Timeout (not supported by CIP)
        BinaryPrimitives.WriteUInt16LittleEndian(buffer.Slice(4, 2), 0);
        // Common Packet Format
        //  Item Count
        BinaryPrimitives.WriteUInt16LittleEndian(buffer.Slice(6, 2), 2);
        //  Address Item (Null)
        //   Type ID
        BinaryPrimitives.WriteUInt16LittleEndian(buffer.Slice(8, 2), 0x0000);
        //   Length
        BinaryPrimitives.WriteUInt16LittleEndian(buffer.Slice(10, 2), 0);
        //  Data Item (Unconnected Message)
        //   Type ID (0x00b2 = Unconnected Message)
        BinaryPrimitives.WriteUInt16LittleEndian(buffer.Slice(12, 2), 0x00b2);
        //   Length
        BinaryPrimitives.WriteUInt16LittleEndian(buffer.Slice(14, 2), (ushort)Message.GetLength());
        //   Data
        Message.Write(buffer.Slice(16));
    }

    public override CipUcmmRRDataResponse<TResponse> ParseResponse(EncapsulatedHeader header, ReadOnlySpan<byte> payload)
    {
        if (header.Command != Command)
        {
            throw new InvalidDataException($"Expected SendCipRRData response (0x{Command:X4}), got 0x{header.Command:X4}");
        }
        if (header.Status != 0)
        {
            throw new InvalidDataException($"SendCipRRData response contained error status 0x{header.Status:X8}.");
        }

        if (payload.Length < 8)
        {
            throw new InvalidDataException("SendCipRRData response payload too short.");
        }

        // SendRRData Response
        var interfaceHandle = BinaryPrimitives.ReadUInt32LittleEndian(payload.Slice(0, 4));
        if (interfaceHandle != 0)
        {
            throw new InvalidDataException($"Expected SendCipRRData response interface handle 0, got {interfaceHandle}.");
        }
        // var timeout = BinaryPrimitives.ReadUInt16LittleEndian(payload.Slice(4, 2));

        // Common Packet Format
        var itemCount = BinaryPrimitives.ReadUInt16LittleEndian(payload.Slice(6, 2));
        if (itemCount < 2)
        {
            throw new InvalidDataException($"Expected SendCipRRData response item count >= 2, got {itemCount}.");
        }

        CipUcmmRRDataResponse<TResponse>? result = null;
        while (itemCount > 0)
        {
            if (payload.Length < 4)
            {
                throw new InvalidDataException("SendCipRRData response payload too short for item header.");
            }
            var typeId = BinaryPrimitives.ReadUInt16LittleEndian(payload.Slice(0, 2));
            var length = BinaryPrimitives.ReadUInt16LittleEndian(payload.Slice(2, 2));
            if (payload.Length < 4 + length)
            {
                throw new InvalidDataException("SendCipRRData response payload too short for item data.");
            }

            var itemData = payload.Slice(4, length);
            if (typeId == 0x00b2) // Unconnected Message
            {
                var messageResponse = Message.ParseResponse(itemData);
                result = new CipUcmmRRDataResponse<TResponse>(messageResponse);
            }
            else if (typeId == 0x0000) { /* Null Address Item, ignore */ }
            else if (typeId == 0x8000) { /* Socket Address Item, ignore */ }
            else if (typeId == 0x8001) { /* Socket Address Item, ignore */ }
            else
            {
                throw new InvalidDataException($"SendCipRRData response contained unknown item type ID 0x{typeId:X4}.");
            }

            payload = payload.Slice(4 + length);
            itemCount--;
        }

        if (result == null)
        {
            throw new InvalidDataException("SendCipRRData response did not contain an Unconnected Message item.");
        }
        return result;
    }
}

public record CipUcmmRRDataResponse<TResponse>(TResponse Response) : EncapsulatedResponse
{
}
