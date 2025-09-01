namespace Rmg.EthernetIP.Messages;

public record UnregisterSessionRequest()
    : ConstantEncapsulatedRequest<EmptyEncapsulatedResponse>(0x0066, [])
{
    public override EmptyEncapsulatedResponse ParseResponse(EncapsulatedHeader header, ReadOnlySpan<byte> payload)
    {
        // UnregisterSession has no payload in the response (and some devices may not reply at all).
        return new EmptyEncapsulatedResponse();
    }
}
