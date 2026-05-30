namespace HdmiSilentCapture.WinForms.Capture;

public interface ICaptureService : IDisposable
{
    event EventHandler<FrameData>? FrameArrived;

    event EventHandler<string>? DeviceLost;

    bool IsRunning { get; }

    IReadOnlyList<CaptureDeviceInfo> GetDevices();

    Task StartAsync(CaptureDeviceInfo device, CaptureOptions options);

    Task StopAsync();
}
