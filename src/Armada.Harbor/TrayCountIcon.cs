namespace Armada.Harbor
{
    using System;
    using System.Globalization;
    using System.IO;
    using Avalonia;
    using Avalonia.Controls;
    using Avalonia.Media;
    using Avalonia.Media.Imaging;
    using Avalonia.Platform;

    /// <summary>
    /// The tray icon with the count of what waits: beside the logo in the macOS menu bar, whose template images have one color,
    /// and as a badge on it elsewhere, where a tray icon is a small square.
    /// </summary>
    internal static class TrayCountIcon
    {
        private const int _Size = 64;

        /// <summary>
        /// Draw the icon.
        /// </summary>
        /// <param name="asset">The logo, a file of Assets.</param>
        /// <param name="count">What waits. 0 is the logo alone.</param>
        /// <returns>The icon, or null when it cannot be drawn.</returns>
        internal static WindowIcon? Draw(string asset, int count)
        {
            try
            {
                using (Stream source = AssetLoader.Open(new Uri("avares://Armada.Harbor/Assets/" + asset)))
                {
                    if (count <= 0) return new WindowIcon(source);
                    using (Bitmap logo = new Bitmap(source))
                    using (RenderTargetBitmap target = Compose(logo, count, OperatingSystem.IsMacOS()))
                    using (MemoryStream png = new MemoryStream())
                    {
                        target.Save(png, new PngBitmapEncoderOptions());
                        png.Position = 0;
                        return new WindowIcon(png);
                    }
                }
            }
            catch (Exception ex) when (ex is FileNotFoundException || ex is InvalidOperationException || ex is NotSupportedException)
            {
                return null;
            }
        }

        private static RenderTargetBitmap Compose(Bitmap logo, int count, bool beside)
        {
            string text = beside ? (count > 99 ? "99+" : count.ToString(CultureInfo.InvariantCulture)) : count > 9 ? "9+" : count.ToString(CultureInfo.InvariantCulture);
            FormattedText number = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.SemiBold), beside ? 48 : 30, beside ? Brushes.Black : Brushes.White);
            int width = beside ? _Size + 8 + (int)Math.Ceiling(number.Width) : _Size;
            RenderTargetBitmap target = new RenderTargetBitmap(new PixelSize(width, _Size));
            using (DrawingContext context = target.CreateDrawingContext())
            {
                context.DrawImage(logo, new Rect(0, 0, _Size, _Size));
                if (beside)
                {
                    context.DrawText(number, new Point(_Size + 8, (_Size - number.Height) / 2));
                }
                else
                {
                    Point center = new Point(_Size - 20, _Size - 20);
                    context.DrawEllipse(new SolidColorBrush(Color.FromRgb(200, 30, 30)), null, center, 20, 20);
                    context.DrawText(number, new Point(center.X - number.Width / 2, center.Y - number.Height / 2));
                }
            }

            return target;
        }
    }
}
