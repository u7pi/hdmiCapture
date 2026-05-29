using HdmiSilentCapture.WinForms.Capture;

namespace HdmiSilentCapture.WinForms.Store;

public sealed class LatestFrameStore
{
    private readonly object _lock = new();
    private FrameData? _latestFrame;

    public void Update(FrameData frame)
    {
        lock (_lock)
        {
            _latestFrame = frame.Clone();
        }
    }

    public FrameData? GetSnapshotFrame()
    {
        lock (_lock)
        {
            return _latestFrame?.Clone();
        }
    }

    public void Clear()
    {
        lock (_lock)
        {
            _latestFrame = null;
        }
    }
}
