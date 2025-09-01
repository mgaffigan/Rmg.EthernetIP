
using System.Buffers.Binary;

namespace Rmg.EthernetIP.Messages;

public record RegisterSessionRequest()
    : ConstantEncapsulatedRequest<RegisterSessionResponse>(0x0065, 
        [/* Version: 0x0001 */ 0x01, 0x00, /* Options: 0 */ 0x00, 0x00])
{
    public override RegisterSessionResponse ParseResponse(EncapsulatedHeader header, ReadOnlySpan<byte> payload)
    {
        if (payload.Length < 4)
        {
            throw new InvalidDataException("RegisterSession response payload too short.");
        }
        if (header.Command != Command)
        {
            throw new InvalidDataException($"Expected RegisterSession response (0x{Command:X4}), got 0x{header.Command:X4}");
        }
        if (header.Status != 0)
        {
            throw new InvalidDataException($"RegisterSession response contained error status 0x{header.Status:X8}.");
        }

        var version = BinaryPrimitives.ReadUInt16LittleEndian(payload.Slice(0, 2));
        if (version != 1)
        {
            throw new InvalidDataException($"Expected RegisterSession response version 1, got {version}.");
        }

        // var options = BinaryPrimitives.ReadUInt16LittleEndian(payload.Slice(2, 2))
        return new RegisterSessionResponse(header.SessionHandle);
    }
}

public record RegisterSessionResponse(uint SessionHandle) : EncapsulatedResponse();
