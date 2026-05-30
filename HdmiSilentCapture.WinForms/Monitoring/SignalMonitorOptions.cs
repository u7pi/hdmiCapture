namespace HdmiSilentCapture.WinForms.Monitoring;

public sealed class SignalMonitorOptions
{
    public int FrameTimeoutSeconds { get; init; } = 2;

    public int CheckIntervalSeconds { get; init; } = 1;

    public byte BlackFrameThreshold { get; init; } = 8;

    public int ErrorConfirmCount { get; init; } = 3;
}
