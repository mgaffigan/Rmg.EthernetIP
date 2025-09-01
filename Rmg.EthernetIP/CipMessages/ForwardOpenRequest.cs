

using System.Buffers.Binary;

namespace Rmg.EthernetIP.CipMessages;

public record ForwardOpenRequest(
    uint OTConnectionID, uint TOConnectionID, ushort ConnectionSerialNumber,
    ushort VendorID, uint OriginatorSerialNumber, uint otPacketRateUs, uint toPacketRateUs,
    CipPath ConnectionPath)
    : MessageRouterRequest<ForwardOpenResponse>(0x54 /* Forward Open */,
        new CipPath(0x06 /* Connection Manager */, 1))
{
    protected override int GetPayloadLength()
    {
        // Fixed size fields (36 bytes) + Connection Path
        return 36 + ConnectionPath.GetLength();
    }

    protected override void WritePayload(Span<byte> buffer)
    {
        // Priority and Time Tick
        buffer[0] = 0x07;
        // Timeout Ticks
        buffer[1] = 0x0c;
        // O->T Connection ID
        BinaryPrimitives.WriteUInt32LittleEndian(buffer.Slice(2, 4), OTConnectionID);
        // T->O Connection ID
        BinaryPrimitives.WriteUInt32LittleEndian(buffer.Slice(6, 4), TOConnectionID);
        // Connection Serial Number
        BinaryPrimitives.WriteUInt16LittleEndian(buffer.Slice(10, 2), ConnectionSerialNumber);
        // Vendor ID
        BinaryPrimitives.WriteUInt16LittleEndian(buffer.Slice(12, 2), VendorID);
        // Originator Serial Number
        BinaryPrimitives.WriteUInt32LittleEndian(buffer.Slice(14, 4), OriginatorSerialNumber);
        // Connection Timeout Multiplier
        buffer[18] = 0x00;
        // Reserved
        buffer[19] = 0x00;
        buffer[20] = 0x00;
        buffer[21] = 0x00;
        // O->T Packet Rate
        BinaryPrimitives.WriteUInt32LittleEndian(buffer.Slice(22, 4), otPacketRateUs);
        // O->T Network Connection Parameters
        // 0x480a = Point to Point, Unicast, Variable
        BinaryPrimitives.WriteUInt16LittleEndian(buffer.Slice(26, 2), 0x480a);
        // T->O Packet Rate
        BinaryPrimitives.WriteUInt32LittleEndian(buffer.Slice(28, 4), toPacketRateUs);
        // T->O Network Connection Parameters
        // 0x2806 = Multicast, Variable
        BinaryPrimitives.WriteUInt16LittleEndian(buffer.Slice(32, 2), 0x2806);
        // Transport Type / Trigger
        buffer[34] = 0x01;
        // Connection Path Size (in words)
        buffer[35] = (byte)(ConnectionPath.GetLength() / 2);
        // Connection Path
        ConnectionPath.Write(buffer.Slice(36));
    }

    protected override ForwardOpenResponse ParseInternal(MessageRouterResponseHeader header, ReadOnlySpan<byte> payload)
    {
        if (header.ReplyService != 0xD4 /* Forward Open + 0x80 */)
        {
            throw new InvalidDataException($"Expected Forward Open response (0xD4), got 0x{header.ReplyService:X2}");
        }
        if (header.Status != 0)
        {
            throw new InvalidDataException($"Forward Open response contained error status 0x{header.Status:X2}.");
        }
        if (payload.Length < 8)
        {
            throw new InvalidDataException("Forward Open response payload too short.");
        }

        // OT Connection ID
        var otConnectionID = BinaryPrimitives.ReadUInt32LittleEndian(payload.Slice(0, 4));
        // TO Connection ID
        var toConnectionID = BinaryPrimitives.ReadUInt32LittleEndian(payload.Slice(4, 4));
        // connection serial number
        var connectionSerialNumber = BinaryPrimitives.ReadUInt16LittleEndian(payload.Slice(8, 2));
        if (connectionSerialNumber != ConnectionSerialNumber)
        {
            throw new InvalidDataException($"Expected Forward Open response connection serial number {ConnectionSerialNumber}, got {connectionSerialNumber}.");
        }
        var vendorID = BinaryPrimitives.ReadUInt16LittleEndian(payload.Slice(10, 2));
        if (vendorID != VendorID)
        {
            throw new InvalidDataException($"Expected Forward Open response vendor ID {VendorID}, got {vendorID}.");
        }
        var originatorSerialNumber = BinaryPrimitives.ReadUInt32LittleEndian(payload.Slice(12, 4));
        if (originatorSerialNumber != OriginatorSerialNumber)
        {
            throw new InvalidDataException($"Expected Forward Open response originator serial number {OriginatorSerialNumber}, got {originatorSerialNumber}.");
        }
        var actualOTPacketRateUs = BinaryPrimitives.ReadUInt32LittleEndian(payload.Slice(16, 4));
        var actualTOPacketRateUs = BinaryPrimitives.ReadUInt32LittleEndian(payload.Slice(20, 4));
        // var extraFields = payload[24];
        // reserved = payload[25];
        // var applicationReply = payload.Slice(26, extraFields);
        return new ForwardOpenResponse(otConnectionID, toConnectionID, connectionSerialNumber, actualOTPacketRateUs, actualTOPacketRateUs);
    }
}

public record ForwardOpenResponse(
    uint OTConnectionID, uint TOConnectionID, ushort ConnectionSerialNumber, 
    uint ActualOTPacketRateUs, uint ActualTOPacketRateUs
) : MessageRouterResponse();
