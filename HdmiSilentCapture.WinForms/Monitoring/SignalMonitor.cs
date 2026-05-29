using HdmiSilentCapture.WinForms.Capture;

namespace HdmiSilentCapture.WinForms.Monitoring;

public sealed class SignalMonitor : IDisposable
{
    private readonly object _syncRoot = new();
    private readonly SignalMonitorOptions _options;
    private readonly System.Windows.Forms.Timer _timer;
    private FrameData? _lastFrame;
    private long _lastFrameTicks;
    private int _abnormalCount;
    private int _normalCount;
    private SignalStatus _status = SignalStatus.Stopped;

    public event EventHandler<SignalStatus>? StatusChanged;

    public SignalStatus Status
    {
        get
        {
            lock (_syncRoot)
            {
                return _status;
            }
        }
    }

    public SignalMonitor(SignalMonitorOptions? options = null)
    {
        _options = options ?? new SignalMonitorOptions();
        _timer = new System.Windows.Forms.Timer
        {
            Interval = Math.Max(1, _options.CheckIntervalSeconds) * 1000
        };
        _timer.Tick += (_, _) => CheckSignal();
    }

    public void Start()
    {
        SetStatus(SignalStatus.Connected);
        _timer.Start();
    }

    public void Stop()
    {
        _timer.Stop();
        lock (_syncRoot)
        {
            _lastFrame = null;
            _lastFrameTicks = 0;
            _abnormalCount = 0;
            _normalCount = 0;
        }

        SetStatus(SignalStatus.Stopped);
    }

    public void MarkDeviceLost()
    {
        _timer.Stop();
        SetStatus(SignalStatus.DeviceLost);
    }

    public void NotifyFrameReceived(FrameData frame)
    {
        lock (_syncRoot)
        {
            _lastFrame = frame.Clone();
            _lastFrameTicks = Environment.TickCount64;
        }
    }

    public void Dispose()
    {
        _timer.Dispose();
    }

    private void CheckSignal()
    {
        FrameData? frame;
        long lastFrameTicks;

        lock (_syncRoot)
        {
            frame = _lastFrame?.Clone();
            lastFrameTicks = _lastFrameTicks;
        }

        var timedOut = lastFrameTicks == 0 || Environment.TickCount64 - lastFrameTicks > _options.FrameTimeoutSeconds * 1000L;
        if (timedOut)
        {
            ConfirmStatus(SignalStatus.NoSignal, false);
            return;
        }

        if (frame is not null && IsBlackFrame(frame))
        {
            ConfirmStatus(SignalStatus.BlackFrame, false);
            return;
        }

        ConfirmStatus(SignalStatus.Connected, true);
    }

    private void ConfirmStatus(SignalStatus candidate, bool isNormal)
    {
        if (isNormal)
        {
            _normalCount++;
            _abnormalCount = 0;
            if (_normalCount >= _options.ErrorConfirmCount)
            {
                SetStatus(candidate);
            }
        }
        else
        {
            _abnormalCount++;
            _normalCount = 0;
            if (_abnormalCount >= _options.ErrorConfirmCount)
            {
                SetStatus(candidate);
            }
        }
    }

    private bool IsBlackFrame(FrameData frame)
    {
        if (frame.PixelFormat != PixelFormatType.Bgr24 || frame.Buffer.Length == 0)
        {
            return false;
        }

        var sampleStep = Math.Max(3, frame.Buffer.Length / 10_000 / 3 * 3);
        long brightness = 0;
        var samples = 0;

        for (var i = 0; i + 2 < frame.Buffer.Length; i += sampleStep)
        {
            brightness += (frame.Buffer[i] + frame.Buffer[i + 1] + frame.Buffer[i + 2]) / 3;
            samples++;
        }

        return samples > 0 && brightness / samples < _options.BlackFrameThreshold;
    }

    private void SetStatus(SignalStatus status)
    {
        var changed = false;
        lock (_syncRoot)
        {
            if (_status != status)
            {
                _status = status;
                changed = true;
            }
        }

        if (changed)
        {
            StatusChanged?.Invoke(this, status);
        }
    }
}
