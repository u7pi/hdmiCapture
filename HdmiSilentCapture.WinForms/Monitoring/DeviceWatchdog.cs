using HdmiSilentCapture.WinForms.Capture;

namespace HdmiSilentCapture.WinForms.Monitoring;

public sealed class DeviceWatchdog
{
    private readonly ICaptureService _captureService;

    public DeviceWatchdog(ICaptureService captureService)
    {
        _captureService = captureService;
    }

    public bool IsDevicePresent(CaptureDeviceInfo device)
    {
        return _captureService.GetDevices().Any(current => current.DevicePath == device.DevicePath || current.Name == device.Name);
    }
}
