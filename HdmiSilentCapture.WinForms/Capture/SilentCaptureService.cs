using System.Diagnostics;
using DirectShowLib;
using HdmiSilentCapture.WinForms.Logs;
using OpenCvSharp;

namespace HdmiSilentCapture.WinForms.Capture;

public sealed class SilentCaptureService : ICaptureService
{
    private readonly object _syncRoot = new();
    private CancellationTokenSource? _captureCts;
    private Task? _captureTask;
    private VideoCapture? _videoCapture;

    public event EventHandler<FrameData>? FrameArrived;
    public event EventHandler<string>? DeviceLost;

    public bool IsRunning { get; private set; }

    public IReadOnlyList<CaptureDeviceInfo> GetDevices()
    {
        try
        {
            return DsDevice.GetDevicesOfCat(FilterCategory.VideoInputDevice)
                .Select((device, index) => new CaptureDeviceInfo
                {
                    Index = index,
                    Name = device.Name,
                    DevicePath = device.DevicePath
                })
                .ToList();
        }
        catch (Exception ex)
        {
            AppLogger.Error("枚举采集设备失败。", ex);
            return Array.Empty<CaptureDeviceInfo>();
        }
    }

    public Task StartAsync(CaptureDeviceInfo device, CaptureOptions options)
    {
        if (device is null)
        {
            throw new ArgumentNullException(nameof(device));
        }

        lock (_syncRoot)
        {
            if (IsRunning)
            {
                throw new InvalidOperationException("采集服务已经在运行。");
            }

            _captureCts = new CancellationTokenSource();
            _videoCapture = OpenDevice(device, options);
            IsRunning = true;
            _captureTask = Task.Run(() => CaptureLoopAsync(options, _captureCts.Token));
        }

        return Task.CompletedTask;
    }

    public async Task StopAsync()
    {
        Task? captureTask;
        CancellationTokenSource? captureCts;

        lock (_syncRoot)
        {
            if (!IsRunning && _captureTask is null)
            {
                return;
            }

            captureTask = _captureTask;
            captureCts = _captureCts;
            IsRunning = false;
            _captureTask = null;
            _captureCts = null;
        }

        if (captureCts is not null)
        {
            await captureCts.CancelAsync();
            captureCts.Dispose();
        }

        if (captureTask is not null)
        {
            try
            {
                await captureTask.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }
        }

        ReleaseCapture();
    }

    public void Dispose()
    {
        StopAsync().GetAwaiter().GetResult();
    }

    private static VideoCapture OpenDevice(CaptureDeviceInfo device, CaptureOptions options)
    {
        var capture = new VideoCapture(device.Index, VideoCaptureAPIs.DSHOW);
        if (!capture.IsOpened())
        {
            capture.Dispose();
            throw new InvalidOperationException($"无法打开采集设备：{device.Name}");
        }

        capture.Set(VideoCaptureProperties.FrameWidth, options.Width);
        capture.Set(VideoCaptureProperties.FrameHeight, options.Height);
        capture.Set(VideoCaptureProperties.Fps, options.Fps);
        capture.Set(VideoCaptureProperties.ConvertRgb, 1);
        return capture;
    }

    private async Task CaptureLoopAsync(CaptureOptions options, CancellationToken cancellationToken)
    {
        var minFrameIntervalMs = Math.Max(1, 1000 / Math.Max(1, options.Fps));
        var stopwatch = Stopwatch.StartNew();
        var lastPublishedMs = 0L;

        using var frame = new Mat();

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var capture = _videoCapture;
                if (capture is null || !capture.IsOpened())
                {
                    RaiseDeviceLost("采集设备已断开或无法读取。");
                    return;
                }

                if (!capture.Read(frame) || frame.Empty())
                {
                    await Task.Delay(100, cancellationToken).ConfigureAwait(false);
                    continue;
                }

                var nowMs = stopwatch.ElapsedMilliseconds;
                if (nowMs - lastPublishedMs < minFrameIntervalMs)
                {
                    continue;
                }

                lastPublishedMs = nowMs;
                FrameArrived?.Invoke(this, ConvertToFrameData(frame, stopwatch.ElapsedMilliseconds));
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            AppLogger.Error("后台采集异常。", ex);
            RaiseDeviceLost(ex.Message);
        }
        finally
        {
            lock (_syncRoot)
            {
                IsRunning = false;
            }
        }
    }

    private static FrameData ConvertToFrameData(Mat mat, long timestampMs)
    {
        using var bgr = new Mat();
        if (mat.Channels() == 3)
        {
            mat.CopyTo(bgr);
        }
        else if (mat.Channels() == 4)
        {
            Cv2.CvtColor(mat, bgr, ColorConversionCodes.BGRA2BGR);
        }
        else
        {
            Cv2.CvtColor(mat, bgr, ColorConversionCodes.GRAY2BGR);
        }

        var length = checked((int)(bgr.Total() * bgr.ElemSize()));
        var bytes = new byte[length];
        System.Runtime.InteropServices.Marshal.Copy(bgr.Data, bytes, 0, bytes.Length);

        return new FrameData
        {
            Buffer = bytes,
            Width = bgr.Cols,
            Height = bgr.Rows,
            TimestampMs = timestampMs,
            PixelFormat = PixelFormatType.Bgr24
        };
    }

    private void RaiseDeviceLost(string message)
    {
        AppLogger.Info($"设备掉线：{message}");
        DeviceLost?.Invoke(this, message);
    }

    private void ReleaseCapture()
    {
        var capture = Interlocked.Exchange(ref _videoCapture, null);
        capture?.Release();
        capture?.Dispose();
    }
}
