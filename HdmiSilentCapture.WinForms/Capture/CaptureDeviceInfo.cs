namespace HdmiSilentCapture.WinForms.Capture;

public sealed class CaptureDeviceInfo
{
    public int Index { get; init; }

    public string Name { get; init; } = string.Empty;

    public string DevicePath { get; init; } = string.Empty;

    public override string ToString() => string.IsNullOrWhiteSpace(Name) ? $"Camera {Index}" : Name;
}
