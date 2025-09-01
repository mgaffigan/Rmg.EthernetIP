namespace Rmg.EthernetIP.Utilities;

internal static class StreamExtensions
{
    public static async Task ReadExactAsync(this Stream stream, Memory<byte> buffer, CancellationToken ct)
    {
        for (var totalRead = 0; totalRead < buffer.Length;)
        {
            var mem = buffer.Slice(totalRead);
            var read = await stream.ReadAsync(mem, ct).ConfigureAwait(false);
            if (read == 0) throw new EndOfStreamException("Remote closed the connection.");
            totalRead += read;
        }
    }
}
