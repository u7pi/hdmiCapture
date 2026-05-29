using HdmiSilentCapture.WinForms.Capture;
using HdmiSilentCapture.WinForms.Config;
using HdmiSilentCapture.WinForms.FileManagement;
using HdmiSilentCapture.WinForms.Logs;
using HdmiSilentCapture.WinForms.Monitoring;
using HdmiSilentCapture.WinForms.Snapshot;
using HdmiSilentCapture.WinForms.Store;

namespace HdmiSilentCapture.WinForms.Forms;

public sealed class MainForm : Form
{
    private readonly AppSettings _settings;
    private readonly ICaptureService _captureService;
    private readonly LatestFrameStore _latestFrameStore = new();
    private readonly SnapshotService _snapshotService = new();
    private readonly SignalMonitor _signalMonitor;

    private ComboBox _cmbDevices = null!;
    private Button _btnRefreshDevices = null!;
    private Label _lblStatus = null!;
    private Label _lblCurrentFormat = null!;
    private TextBox _txtOutputDirectory = null!;
    private Button _btnSelectDirectory = null!;
    private ComboBox _cmbImageFormat = null!;
    private NumericUpDown _numJpegQuality = null!;
    private Button _btnStart = null!;
    private Button _btnStop = null!;
    private Button _btnSnapshot = null!;
    private Button _btnRefreshFiles = null!;
    private Button _btnOpenDirectory = null!;
    private Button _btnDeleteFile = null!;
    private ListView _lstFiles = null!;

    public MainForm()
    {
        _settings = AppSettings.Load();
        _captureService = new SilentCaptureService();
        _signalMonitor = new SignalMonitor(_settings.Monitor.ToOptions());

        InitializeComponent();
        WireEvents();
        InitializeState();
    }

    protected override async void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        await StopCaptureAsync();
        _signalMonitor.Dispose();
        _captureService.Dispose();
    }

    private void InitializeComponent()
    {
        Text = "HDMI 静默采集截图工具";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(820, 560);
        Size = new Size(920, 650);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(12)
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(root);

        var title = new Label
        {
            Text = "HDMI 静默采集截图工具",
            Font = new Font(Font.FontFamily, 16, FontStyle.Bold),
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 12)
        };
        root.Controls.Add(title, 0, 0);

        var content = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 230
        };
        root.Controls.Add(content, 0, 1);

        var settingsPanel = CreateSettingsPanel();
        content.Panel1.Controls.Add(settingsPanel);

        var filesPanel = CreateFilesPanel();
        content.Panel2.Controls.Add(filesPanel);

        _lblStatus = new Label
        {
            AutoSize = true,
            Text = "采集状态：未连接",
            Padding = new Padding(0, 10, 0, 0)
        };
        root.Controls.Add(_lblStatus, 0, 2);
    }

    private Control CreateSettingsPanel()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 6,
            Padding = new Padding(0, 0, 0, 8)
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));

        _cmbDevices = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _btnRefreshDevices = new Button { Text = "刷新设备", Dock = DockStyle.Fill };
        _lblCurrentFormat = new Label { Text = FormatCaptureOptions(_settings.Capture), AutoSize = true, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        _txtOutputDirectory = new TextBox { Text = _settings.Snapshot.OutputDirectory, Dock = DockStyle.Fill };
        _btnSelectDirectory = new Button { Text = "选择目录", Dock = DockStyle.Fill };
        _cmbImageFormat = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbImageFormat.Items.AddRange(new object[] { "PNG", "JPG" });
        _cmbImageFormat.SelectedItem = _settings.Snapshot.DefaultFormat == SnapshotImageFormat.Png ? "PNG" : "JPG";
        _numJpegQuality = new NumericUpDown { Minimum = 1, Maximum = 100, Value = Math.Clamp(_settings.Snapshot.JpegQuality, 1, 100), Dock = DockStyle.Left, Width = 90 };
        _btnStart = new Button { Text = "开始连接", Dock = DockStyle.Fill };
        _btnStop = new Button { Text = "停止连接", Dock = DockStyle.Fill, Enabled = false };
        _btnSnapshot = new Button { Text = "抓图", Dock = DockStyle.Fill, Enabled = false };

        AddRow(panel, 0, "采集设备：", _cmbDevices, _btnRefreshDevices, null);
        AddRow(panel, 1, "当前格式：", _lblCurrentFormat, null, null);
        AddRow(panel, 2, "保存目录：", _txtOutputDirectory, _btnSelectDirectory, null);
        AddRow(panel, 3, "图片格式：", _cmbImageFormat, new Label { Text = "JPG质量：", TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill }, _numJpegQuality);
        AddRow(panel, 4, string.Empty, _btnStart, _btnStop, _btnSnapshot);

        var hint = new Label
        {
            Text = "提示：软件不做实时视频预览，只在后台低频采集并缓存最新一帧。",
            AutoSize = true,
            ForeColor = Color.DimGray,
            Dock = DockStyle.Fill
        };
        panel.Controls.Add(hint, 1, 5);
        panel.SetColumnSpan(hint, 3);

        return panel;
    }

    private Control CreateFilesPanel()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1
        };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var toolbar = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 0, 0, 8)
        };
        toolbar.Controls.Add(new Label { Text = "截图文件列表", AutoSize = true, Font = new Font(Font.FontFamily, 10, FontStyle.Bold), Margin = new Padding(0, 7, 16, 0) });
        _btnRefreshFiles = new Button { Text = "刷新列表", AutoSize = true };
        _btnOpenDirectory = new Button { Text = "打开目录", AutoSize = true };
        _btnDeleteFile = new Button { Text = "删除选中", AutoSize = true };
        toolbar.Controls.Add(_btnRefreshFiles);
        toolbar.Controls.Add(_btnOpenDirectory);
        toolbar.Controls.Add(_btnDeleteFile);
        panel.Controls.Add(toolbar, 0, 0);

        _lstFiles = new ListView
        {
            Dock = DockStyle.Fill,
            FullRowSelect = true,
            View = View.Details,
            MultiSelect = false
        };
        _lstFiles.Columns.Add("文件名", 360);
        _lstFiles.Columns.Add("创建时间", 180);
        _lstFiles.Columns.Add("大小", 100);
        _lstFiles.Columns.Add("完整路径", 260);
        panel.Controls.Add(_lstFiles, 0, 1);

        return panel;
    }

    private static void AddRow(TableLayoutPanel panel, int row, string labelText, Control value, Control? extra1, Control? extra2)
    {
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        panel.Controls.Add(new Label { Text = labelText, TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill }, 0, row);
        panel.Controls.Add(value, 1, row);
        if (extra1 is not null)
        {
            panel.Controls.Add(extra1, 2, row);
        }

        if (extra2 is not null)
        {
            panel.Controls.Add(extra2, 3, row);
        }
    }

    private void WireEvents()
    {
        _captureService.FrameArrived += OnFrameArrived;
        _captureService.DeviceLost += OnDeviceLost;
        _signalMonitor.StatusChanged += (_, status) => BeginInvoke(new Action(() => UpdateStatus(ToStatusText(status))));
        _btnRefreshDevices.Click += (_, _) => RefreshDevices();
        _btnStart.Click += async (_, _) => await StartCaptureAsync();
        _btnStop.Click += async (_, _) => await StopCaptureAsync();
        _btnSnapshot.Click += (_, _) => SaveSnapshot();
        _btnSelectDirectory.Click += (_, _) => SelectOutputDirectory();
        _btnRefreshFiles.Click += (_, _) => RefreshFileList();
        _btnOpenDirectory.Click += (_, _) => CreateFileManager().OpenDirectory();
        _btnDeleteFile.Click += (_, _) => DeleteSelectedFile();
    }

    private void InitializeState()
    {
        Directory.CreateDirectory(_txtOutputDirectory.Text);
        RefreshDevices();
        RefreshFileList();
    }

    private void RefreshDevices()
    {
        var previous = (_cmbDevices.SelectedItem as CaptureDeviceInfo)?.DevicePath;
        var devices = _captureService.GetDevices();
        _cmbDevices.DataSource = devices.ToList();
        _cmbDevices.DisplayMember = nameof(CaptureDeviceInfo.Name);
        _cmbDevices.SelectedItem = devices.FirstOrDefault(device => device.DevicePath == previous) ?? devices.FirstOrDefault();
        _btnStart.Enabled = devices.Count > 0 && !_captureService.IsRunning;
        UpdateStatus(devices.Count == 0 ? "未检测到 HDMI 采集卡，请检查 USB 连接。" : "未连接");
    }

    private async Task StartCaptureAsync()
    {
        if (_cmbDevices.SelectedItem is not CaptureDeviceInfo device)
        {
            MessageBox.Show("未检测到 HDMI 采集卡，请检查 USB 连接。", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            await _captureService.StartAsync(device, _settings.Capture);
            _signalMonitor.Start();
            _btnStart.Enabled = false;
            _btnStop.Enabled = true;
            _btnSnapshot.Enabled = true;
            UpdateStatus("已连接，静默采集中");
        }
        catch (Exception ex)
        {
            AppLogger.Error("启动采集失败。", ex);
            MessageBox.Show($"启动采集失败：{ex.Message}", Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            UpdateStatus("启动采集失败");
        }
    }

    private async Task StopCaptureAsync()
    {
        try
        {
            await _captureService.StopAsync();
            _latestFrameStore.Clear();
            _signalMonitor.Stop();
        }
        catch (Exception ex)
        {
            AppLogger.Error("停止采集失败。", ex);
        }
        finally
        {
            _btnStart.Enabled = _cmbDevices.Items.Count > 0;
            _btnStop.Enabled = false;
            _btnSnapshot.Enabled = false;
            UpdateStatus("已停止");
        }
    }

    private void OnFrameArrived(object? sender, FrameData frame)
    {
        _latestFrameStore.Update(frame);
        _signalMonitor.NotifyFrameReceived(frame);
    }

    private void OnDeviceLost(object? sender, string message)
    {
        BeginInvoke(new Action(async () =>
        {
            _signalMonitor.MarkDeviceLost();
            _latestFrameStore.Clear();
            await _captureService.StopAsync();
            _btnStart.Enabled = true;
            _btnStop.Enabled = false;
            _btnSnapshot.Enabled = false;
            UpdateStatus($"设备掉线：{message}");
        }));
    }

    private void SaveSnapshot()
    {
        var frame = _latestFrameStore.GetSnapshotFrame();
        if (frame is null)
        {
            MessageBox.Show("当前没有可用画面，请检查 HDMI 信号或采集卡连接。", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            var options = new SnapshotOptions
            {
                OutputDirectory = _txtOutputDirectory.Text,
                Format = string.Equals(_cmbImageFormat.Text, "PNG", StringComparison.OrdinalIgnoreCase) ? SnapshotImageFormat.Png : SnapshotImageFormat.Jpeg,
                JpegQuality = (long)_numJpegQuality.Value
            };
            var filePath = _snapshotService.SaveSnapshot(frame, options);
            UpdateStatus($"抓图成功：{filePath}");
            RefreshFileList();
        }
        catch (Exception ex)
        {
            AppLogger.Error("抓图失败。", ex);
            MessageBox.Show($"抓图失败：{ex.Message}", Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void SelectOutputDirectory()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "选择截图保存目录",
            SelectedPath = Directory.Exists(_txtOutputDirectory.Text) ? _txtOutputDirectory.Text : Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _txtOutputDirectory.Text = dialog.SelectedPath;
            RefreshFileList();
        }
    }

    private void RefreshFileList()
    {
        _lstFiles.Items.Clear();
        foreach (var file in CreateFileManager().GetImageFiles())
        {
            var item = new ListViewItem(file.FileName) { Tag = file };
            item.SubItems.Add(file.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"));
            item.SubItems.Add(FormatSize(file.SizeBytes));
            item.SubItems.Add(file.FullPath);
            _lstFiles.Items.Add(item);
        }
    }

    private void DeleteSelectedFile()
    {
        if (_lstFiles.SelectedItems.Count == 0 || _lstFiles.SelectedItems[0].Tag is not CaptureFileInfo file)
        {
            return;
        }

        if (MessageBox.Show($"确定删除 {file.FileName}？", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        {
            CreateFileManager().Delete(file);
            RefreshFileList();
        }
    }

    private FileManager CreateFileManager() => new(_txtOutputDirectory.Text);

    private void UpdateStatus(string text)
    {
        _lblStatus.Text = $"采集状态：{text}";
    }

    private static string FormatCaptureOptions(CaptureOptions options) => $"{options.Width}x{options.Height} @ {options.Fps}fps，{options.PreferredPixelFormat}";

    private static string ToStatusText(SignalStatus status)
    {
        return status switch
        {
            SignalStatus.Connected => "已连接，静默采集中",
            SignalStatus.NoSignal => "无信号：超过指定时间未收到新帧",
            SignalStatus.BlackFrame => "无信号/黑屏：画面亮度过低",
            SignalStatus.Frozen => "画面冻结",
            SignalStatus.DeviceLost => "设备掉线",
            _ => "已停止"
        };
    }

    private static string FormatSize(long bytes)
    {
        if (bytes < 1024)
        {
            return $"{bytes} B";
        }

        if (bytes < 1024 * 1024)
        {
            return $"{bytes / 1024d:F1} KB";
        }

        return $"{bytes / 1024d / 1024d:F1} MB";
    }
}
