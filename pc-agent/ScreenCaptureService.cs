using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace PcAgent;

public sealed class ScreenCaptureService
{
    private readonly object _gate = new();

    public object GetScreenInfo()
    {
        var bounds = GetBounds();
        return new
        {
            width = bounds.Width,
            height = bounds.Height
        };
    }

    public byte[] CaptureJpeg(int maxWidth = 1280, long quality = 68L)
    {
        lock (_gate)
        {
            var bounds = GetBounds();
            using var source = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format24bppRgb);
            using (var graphics = Graphics.FromImage(source))
            {
                graphics.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, bounds.Size, CopyPixelOperation.SourceCopy);
            }

            using var output = ResizeIfNeeded(source, maxWidth);
            using var stream = new MemoryStream();
            var encoder = GetJpegEncoder();

            if (encoder is null)
            {
                output.Save(stream, ImageFormat.Jpeg);
            }
            else
            {
                using var parameters = new EncoderParameters(1);
                parameters.Param[0] = new EncoderParameter(Encoder.Quality, quality);
                output.Save(stream, encoder, parameters);
            }

            return stream.ToArray();
        }
    }

    public Point MapNormalizedPoint(double x, double y)
    {
        var bounds = GetBounds();
        var clampedX = Math.Clamp(x, 0, 1);
        var clampedY = Math.Clamp(y, 0, 1);
        return new Point(
            bounds.Left + (int)Math.Round((bounds.Width - 1) * clampedX),
            bounds.Top + (int)Math.Round((bounds.Height - 1) * clampedY));
    }

    private static Rectangle GetBounds()
    {
        var screen = Screen.PrimaryScreen ?? throw new InvalidOperationException("No primary screen found.");
        return screen.Bounds;
    }

    private static Bitmap ResizeIfNeeded(Bitmap source, int maxWidth)
    {
        if (source.Width <= maxWidth)
        {
            return new Bitmap(source);
        }

        var scale = maxWidth / (double)source.Width;
        var width = maxWidth;
        var height = Math.Max(1, (int)Math.Round(source.Height * scale));
        var resized = new Bitmap(width, height, PixelFormat.Format24bppRgb);
        using var graphics = Graphics.FromImage(resized);
        graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
        graphics.DrawImage(source, 0, 0, width, height);
        return resized;
    }

    private static ImageCodecInfo? GetJpegEncoder()
    {
        return ImageCodecInfo.GetImageEncoders()
            .FirstOrDefault(codec => string.Equals(codec.MimeType, "image/jpeg", StringComparison.OrdinalIgnoreCase));
    }
}
