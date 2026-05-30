using System.Diagnostics;

namespace HdmiSilentCapture.WinForms.FileManagement;

public sealed class FileManager
{
    private readonly string _directory;

    public FileManager(string directory)
    {
        _directory = directory;
        Directory.CreateDirectory(_directory);
    }

    public IReadOnlyList<CaptureFileInfo> GetImageFiles()
    {
        return Directory
            .EnumerateFiles(_directory)
            .Where(IsImageFile)
            .Select(path => new FileInfo(path))
            .OrderByDescending(file => file.CreationTime)
            .Select(file => new CaptureFileInfo
            {
                FileName = file.Name,
                FullPath = file.FullName,
                SizeBytes = file.Length,
                CreatedAt = file.CreationTime
            })
            .ToList();
    }

    public void OpenDirectory()
    {
        Directory.CreateDirectory(_directory);
        Process.Start(new ProcessStartInfo
        {
            FileName = _directory,
            UseShellExecute = true
        });
    }

    public void Delete(CaptureFileInfo file)
    {
        if (File.Exists(file.FullPath))
        {
            File.Delete(file.FullPath);
        }
    }

    private static bool IsImageFile(string path)
    {
        var ext = Path.GetExtension(path).ToLowerInvariant();
        return ext is ".jpg" or ".jpeg" or ".png";
    }
}
