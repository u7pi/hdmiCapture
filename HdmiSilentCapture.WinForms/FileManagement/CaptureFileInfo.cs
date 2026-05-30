namespace HdmiSilentCapture.WinForms.FileManagement;

public sealed class CaptureFileInfo
{
    public string FileName { get; init; } = string.Empty;

    public string FullPath { get; init; } = string.Empty;

    public long SizeBytes { get; init; }

    public DateTime CreatedAt { get; init; }

    public override string ToString() => FileName;
}
