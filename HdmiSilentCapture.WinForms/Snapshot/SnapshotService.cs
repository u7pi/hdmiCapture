using System.Drawing;
using System.Drawing.Imaging;
using HdmiSilentCapture.WinForms.Capture;

namespace HdmiSilentCapture.WinForms.Snapshot;

public sealed class SnapshotService
{
    public string SaveSnapshot(FrameData frame, SnapshotOptions options)
    {
        if (frame is null)
        {
            throw new ArgumentNullException(nameof(frame));
        }

        if (options is null)
        {
            throw new ArgumentNullException(nameof(options));
        }

        Directory.CreateDirectory(options.OutputDirectory);
        var extension = options.Format == SnapshotImageFormat.Png ? ".png" : ".jpg";
        var filePath = Path.Combine(options.OutputDirectory, $"capture_{DateTime.Now:yyyyMMdd_HHmmss_fff}{extension}");

        using var bitmap = ToBitmap(frame);
        if (options.Format == SnapshotImageFormat.Png)
        {
            bitmap.Save(filePath, ImageFormat.Png);
        }
        else
        {
            SaveJpeg(bitmap, filePath, options.JpegQuality);
        }

        return filePath;
    }

    private static Bitmap ToBitmap(FrameData frame)
    {
        return frame.PixelFormat switch
        {
            PixelFormatType.Bgr24 => Bgr24ToBitmap(frame),
            PixelFormatType.Bgra32 => Bgra32ToBitmap(frame),
            _ => throw new NotSupportedException($"暂不支持保存像素格式：{frame.PixelFormat}")
        };
    }

    private static Bitmap Bgr24ToBitmap(FrameData frame)
    {
        var expectedLength = frame.Width * frame.Height * 3;
        if (frame.Buffer.Length < expectedLength)
        {
            throw new InvalidOperationException("帧数据长度不足，无法生成图片。");
        }

        var bitmap = new Bitmap(frame.Width, frame.Height, PixelFormat.Format24bppRgb);
        var data = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.WriteOnly, bitmap.PixelFormat);
        try
        {
            CopyRows(frame.Buffer, data.Scan0, frame.Width * 3, data.Stride, frame.Height);
        }
        finally
        {
            bitmap.UnlockBits(data);
        }

        return bitmap;
    }

    private static Bitmap Bgra32ToBitmap(FrameData frame)
    {
        var expectedLength = frame.Width * frame.Height * 4;
        if (frame.Buffer.Length < expectedLength)
        {
            throw new InvalidOperationException("帧数据长度不足，无法生成图片。");
        }

        var bitmap = new Bitmap(frame.Width, frame.Height, PixelFormat.Format32bppArgb);
        var data = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.WriteOnly, bitmap.PixelFormat);
        try
        {
            CopyRows(frame.Buffer, data.Scan0, frame.Width * 4, data.Stride, frame.Height);
        }
        finally
        {
            bitmap.UnlockBits(data);
        }

        return bitmap;
    }

    private static void CopyRows(byte[] source, IntPtr destination, int sourceStride, int destinationStride, int height)
    {
        for (var row = 0; row < height; row++)
        {
            var sourceOffset = row * sourceStride;
            var destinationOffset = IntPtr.Add(destination, row * destinationStride);
            System.Runtime.InteropServices.Marshal.Copy(source, sourceOffset, destinationOffset, sourceStride);
        }
    }

    private static void SaveJpeg(Bitmap bitmap, string filePath, long quality)
    {
        var encoder = ImageCodecInfo.GetImageEncoders().First(codec => codec.FormatID == ImageFormat.Jpeg.Guid);
        using var encoderParameters = new EncoderParameters(1);
        encoderParameters.Param[0] = new EncoderParameter(Encoder.Quality, Math.Clamp(quality, 1, 100));
        bitmap.Save(filePath, encoder, encoderParameters);
    }
}
