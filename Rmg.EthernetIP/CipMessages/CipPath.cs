
namespace Rmg.EthernetIP.CipMessages;

public record CipPath
{
    public ReadOnlyMemory<byte> Path { get; }

    public CipPath(ReadOnlyMemory<byte> path)
    {
        if (path.Length % 2 != 0 || path.Length < 2)
        {
            throw new ArgumentException("CIP path must be an even number of bytes between 2 and 255", nameof(path));
        }

        Path = path;
    }

    public CipPath(byte cipClass, byte cipInstance)
        : this(new byte[] { 0x20, cipClass, 0x24, cipInstance })
    {
        // nop
    }

    public CipPath(string stringPath)
        : this(Convert.FromHexString(stringPath))
    {
        // nop
    }

    public int GetLength() => Path.Length;
    public void Write(Span<byte> buffer)
    {
        if (buffer.Length < Path.Length)
        {
            throw new ArgumentException("Buffer too small", nameof(buffer));
        }
        Path.Span.CopyTo(buffer);
    }
}