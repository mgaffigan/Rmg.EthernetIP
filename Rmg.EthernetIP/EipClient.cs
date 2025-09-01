using Rmg.EthernetIP.CipMessages;
using Rmg.EthernetIP.Messages;
using Rmg.EthernetIP.Utilities;
using System.Net.Sockets;

namespace Rmg.EthernetIP;

/// <summary>
/// Minimal explicit EIP client over TCP (port 44818) for encapsulation frames.
/// </summary>
public sealed class EipClient : IAsyncDisposable
{
    private readonly TcpClient tcp;
    private readonly uint sessionHandle;
    private readonly Stream stream;
    private readonly AsyncLock _ioLock = new();

    private ulong contextSeed = 1;

    private EipClient(TcpClient tcp, Stream stream, uint sessionHandle)
    {
        this.tcp = tcp;
        this.stream = stream;
        this.sessionHandle = sessionHandle;
    }

    public static async Task<EipClient> ConnectAsync(string host, int port = 44818, CancellationToken cancellationToken = default)
    {
        var tcp = new TcpClient();
        using var _ = cancellationToken.Register(tcp.Dispose);
        await tcp.ConnectAsync(host, port);
        try
        {
            var stream = tcp.GetStream();
            var newSession = await new RegisterSessionRequest()
                .TransceiveAsync(stream, 0, 1, cancellationToken)
                .ConfigureAwait(false);

            return new EipClient(tcp, stream, newSession.SessionHandle);
        }
        catch
        {
            tcp.Dispose();
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            // Unregister is fire-and-forget
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(0.5));
            await new UnregisterSessionRequest()
                .WriteAsync(stream, sessionHandle, NextContext(), cts.Token)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // nop
        }
        finally
        {
            stream?.Dispose();
            tcp?.Dispose();
            _ioLock.Dispose();
        }
    }

    /// <summary>
    /// Transceive an EIP request/response pair.
    /// </summary>
    public async Task<TResponse> TransceiveAsync<TResponse>(EncapsulatedRequest<TResponse> request, CancellationToken cancellationToken = default)
        where TResponse : EncapsulatedResponse
    {
        using (await _ioLock.AcquireAsync(cancellationToken).ConfigureAwait(false))
        {
            return await request.TransceiveAsync(stream, sessionHandle, NextContext(), cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Transceive a CIP request/response pair.
    /// </summary>
    public async Task<TResponse> TransceiveAsync<TResponse>(MessageRouterRequest<TResponse> request, CancellationToken cancellationToken = default)
        where TResponse : MessageRouterResponse
    {
        var cipRequest = new CipUcmmRRDataRequest<TResponse>(request);
        var cipResponse = await TransceiveAsync(cipRequest, cancellationToken).ConfigureAwait(false);
        return cipResponse.Response;
    }

    private ulong NextContext() => unchecked(contextSeed += 1);
}
