using System.Text.Json;
using System.Text.Json.Serialization;
using HdmiSilentCapture.WinForms.Capture;
using HdmiSilentCapture.WinForms.Monitoring;
using HdmiSilentCapture.WinForms.Snapshot;

namespace HdmiSilentCapture.WinForms.Config;

public sealed class AppSettings
{
    public CaptureOptions Capture { get; init; } = new();

    public SnapshotSection Snapshot { get; init; } = new();

    public MonitorSection Monitor { get; init; } = new();

    public UiSection Ui { get; init; } = new();

    public static AppSettings Load()
    {
        var configPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!File.Exists(configPath))
        {
            return new AppSettings();
        }

        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };
        options.Converters.Add(new JsonStringEnumConverter());

        return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(configPath), options) ?? new AppSettings();
    }

    public sealed class SnapshotSection
    {
        public string OutputDirectory { get; init; } = @"D:\CaptureImages";

        public SnapshotImageFormat DefaultFormat { get; init; } = SnapshotImageFormat.Png;

        public long JpegQuality { get; init; } = 95;
    }

    public sealed class MonitorSection
    {
        public bool EnableSignalMonitor { get; init; } = true;

        public int FrameTimeoutSeconds { get; init; } = 2;

        public int CheckIntervalSeconds { get; init; } = 1;

        public byte BlackFrameThreshold { get; init; } = 8;

        public int ErrorConfirmCount { get; init; } = 3;

        public SignalMonitorOptions ToOptions() => new()
        {
            FrameTimeoutSeconds = FrameTimeoutSeconds,
            CheckIntervalSeconds = CheckIntervalSeconds,
            BlackFrameThreshold = BlackFrameThreshold,
            ErrorConfirmCount = ErrorConfirmCount
        };
    }

    public sealed class UiSection
    {
        public bool EnablePreviewByDefault { get; init; }
    }
}
