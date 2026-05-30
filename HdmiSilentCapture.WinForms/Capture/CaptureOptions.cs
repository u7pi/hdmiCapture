namespace HdmiSilentCapture.WinForms.Capture;

public sealed class CaptureOptions
{
    public int Width { get; init; } = 1920;

    public int Height { get; init; } = 1080;

    public int Fps { get; init; } = 10;

    public PixelFormatType PreferredPixelFormat { get; init; } = PixelFormatType.Bgr24;
}
