namespace HdmiSilentCapture.WinForms.Capture;

public sealed class FrameData
{
    public byte[] Buffer { get; init; } = Array.Empty<byte>();

    public int Width { get; init; }

    public int Height { get; init; }

    public long TimestampMs { get; init; }

    public PixelFormatType PixelFormat { get; init; }

    public FrameData Clone()
    {
        return new FrameData
        {
            Buffer = Buffer.ToArray(),
            Width = Width,
            Height = Height,
            TimestampMs = TimestampMs,
            PixelFormat = PixelFormat
        };
    }
}
