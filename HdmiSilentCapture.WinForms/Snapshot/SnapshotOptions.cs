namespace HdmiSilentCapture.WinForms.Snapshot;

public sealed class SnapshotOptions
{
    public string OutputDirectory { get; init; } = @"D:\CaptureImages";

    public SnapshotImageFormat Format { get; init; } = SnapshotImageFormat.Png;

    public long JpegQuality { get; init; } = 95;
}
