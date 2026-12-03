using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MediaPilot.Brand;

/// <summary>
/// Builds the artwork that the Microsoft Store asks for the listing.
/// </summary>
/// <remarks>
/// <para>
/// The Store asks for two kinds of artwork: the poster, that is used as the
/// logo of the application in the clients of Windows 10 and 11, and the box,
/// that is used in the layouts of the Store. Both are built over the mark of
/// the product and in the palette of the product, so the listing looks like
/// the application and not like a picture of another program.
/// </para>
/// <para>
/// The Store writes its own text over the bottom third of these images, and
/// it may also apply a gradient there, so nothing is drawn in that band: the
/// mark, the name of the product and the line of the brand live in the two
/// thirds above.
/// </para>
/// </remarks>
internal static class StoreArtwork
{
    /// <summary>The name of the product, as the visitor of the Store reads it.</summary>
    private const string ProductName = "MediaPilot";

    /// <summary>The first part of the name, painted in the color of the text.</summary>
    private const string NameHead = "Media";

    /// <summary>The second part of the name, painted in the color of the brand.</summary>
    private const string NameTail = "Pilot";

    /// <summary>The width of the design canvas of the poster, in pixels.</summary>
    private const int PosterDesignWidth = 720;

    /// <summary>The height of the design canvas of the poster, in pixels.</summary>
    private const int PosterDesignHeight = 1080;

    /// <summary>The width of the design canvas of the box, in pixels.</summary>
    private const int BoxDesignWidth = 1080;

    /// <summary>The height of the design canvas of the box, in pixels.</summary>
    private const int BoxDesignHeight = 1080;

    /// <summary>
    /// The families of the text of the name, in the order of preference. The
    /// face is the one of the interface of the product, so the name of the
    /// application and the name in the window look the same.
    /// </summary>
    private const string FontFamilies = "Segoe UI";

    /// <summary>The color of the first part of the name of the product.</summary>
    private static Color NameColor { get; } = Color.FromRgb(0xF2, 0xF4, 0xF8);

    /// <summary>The color of the background at the top of the artwork.</summary>
    private static Color BackdropStart { get; } = Color.FromRgb(0x24, 0x28, 0x31);

    /// <summary>The color of the background at the bottom of the artwork.</summary>
    private static Color BackdropEnd { get; } = Color.FromRgb(0x0B, 0x0D, 0x11);

    /// <summary>
    /// Builds the poster art of the listing.
    /// </summary>
    /// <param name="width">The width of the result, in pixels.</param>
    /// <param name="height">The height of the result, in pixels.</param>
    /// <returns>The bytes of the PNG file.</returns>
    public static byte[] BuildPoster(int width, int height)
    {
        var scale = width / (double)PosterDesignWidth;

        var visual = new DrawingVisual();

        using (var context = visual.RenderOpen())
        {
            DrawBackdrop(context, width, height);

            // The mark sits in the upper band, with the name of the product
            // below it. Everything is above the third that the Store covers.
            DrawMark(context, width / 2.0, 320 * scale, 130 * scale);
            DrawName(context, width / 2.0, 495 * scale, 78 * scale);
            DrawAccent(context, width / 2.0, 630 * scale, 160 * scale, 6 * scale);
        }

        return EncodePng(visual, width, height);
    }

    /// <summary>
    /// Builds the box art of the listing.
    /// </summary>
    /// <param name="width">The width of the result, in pixels.</param>
    /// <param name="height">The height of the result, in pixels.</param>
    /// <returns>The bytes of the PNG file.</returns>
    public static byte[] BuildBox(int width, int height)
    {
        var scale = width / (double)BoxDesignWidth;

        var visual = new DrawingVisual();

        using (var context = visual.RenderOpen())
        {
            DrawBackdrop(context, width, height);

            DrawMark(context, width / 2.0, 380 * scale, 100 * scale);
            DrawName(context, width / 2.0, 520 * scale, 88 * scale);
            DrawAccent(context, width / 2.0, 660 * scale, 180 * scale, 7 * scale);
        }

        return EncodePng(visual, width, height);
    }

    /// <summary>
    /// Draws the background of the artwork.
    /// </summary>
    /// <param name="context">The context that receives the drawing.</param>
    /// <param name="width">The width of the canvas, in pixels.</param>
    /// <param name="height">The height of the canvas, in pixels.</param>
    private static void DrawBackdrop(DrawingContext context, int width, int height)
    {
        // The background is darker than the tile of the mark, so the mark
        // reads as an object over it and not as a part of it.
        var gradient = new LinearGradientBrush(
            BackdropStart,
            BackdropEnd,
            new Point(0, 0),
            new Point(0.6, 1));

        context.DrawRectangle(gradient, null, new Rect(0, 0, width, height));
    }

    /// <summary>
    /// Draws the mark of the product, with the halo of the brand behind it.
    /// </summary>
    /// <param name="context">The context that receives the drawing.</param>
    /// <param name="centerX">The horizontal center of the mark, in pixels.</param>
    /// <param name="size">The side of the mark, in pixels.</param>
    /// <param name="top">The top of the mark, in pixels.</param>
    private static void DrawMark(DrawingContext context, double centerX, double size, double top)
    {
        // The halo is the color of the brand, almost transparent, and it gives
        // the mark the depth that a flat background does not have.
        var halo = new RadialGradientBrush
        {
            Center = new Point(0.5, 0.5),
            GradientOrigin = new Point(0.5, 0.5),
            RadiusX = 0.5,
            RadiusY = 0.5,
        };

        halo.GradientStops.Add(new GradientStop(Color.FromArgb(110, 0xFF, 0x8A, 0x2B), 0));
        halo.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0xFF, 0x8A, 0x2B), 1));

        // The halo is a little wider than the tile, so the light of the brand
        // bleeds around the mark instead of floating far away from it.
        var radius = size * 0.70;
        var middle = top + (size / 2.0);

        context.DrawEllipse(halo, null, new Point(centerX, middle), radius, radius);

        // The mark is drawn as a drawing and not as a raster, so the
        // rasterizer paints it at the resolution of the canvas.
        var drawing = IconRenderer.CreateDrawing(BrandPalette.Active, BrandShape.Regular, drawTile: true);

        var scale = size / BrandGeometry.CanvasSize;
        var transform = new TransformGroup();
        transform.Children.Add(new ScaleTransform(scale, scale));
        transform.Children.Add(new TranslateTransform(centerX - (size / 2.0), top));

        context.PushTransform(transform);
        context.DrawDrawing(drawing);
        context.Pop();
    }

    /// <summary>
    /// Draws the name of the product under the mark.
    /// </summary>
    /// <remarks>
    /// The name is in two colors: the first part in the color of the text and
    /// the second one in the color of the brand, which is the orange of the
    /// bars of the mark. The name is the one thing that the Store writes over
    /// the image, so it is drawn here and not inside the mark.
    /// </remarks>
    /// <param name="context">The context that receives the drawing.</param>
    /// <param name="centerX">The horizontal center of the name, in pixels.</param>
    /// <param name="top">The top of the name, in pixels.</param>
    /// <param name="fontSize">The size of the text, in pixels.</param>
    private static void DrawName(DrawingContext context, double centerX, double top, double fontSize)
    {
        var typeface = new Typeface(
            new FontFamily(FontFamilies),
            FontStyles.Normal,
            FontWeights.SemiBold,
            FontStretches.Normal);

        var head = BuildText(NameHead, typeface, fontSize, NameColor);
        var tail = BuildText(NameTail, typeface, fontSize, BrandPalette.BrandOrange);

        var left = centerX - ((head.Width + tail.Width) / 2.0);

        context.DrawText(head, new Point(left, top));
        context.DrawText(tail, new Point(left + head.Width, top));
    }

    /// <summary>
    /// Draws the line of the brand, from the orange to the lime.
    /// </summary>
    /// <param name="context">The context that receives the drawing.</param>
    /// <param name="centerX">The horizontal center of the line, in pixels.</param>
    /// <param name="top">The top of the line, in pixels.</param>
    /// <param name="width">The width of the line, in pixels.</param>
    /// <param name="thickness">The thickness of the line, in pixels.</param>
    private static void DrawAccent(DrawingContext context, double centerX, double top, double width, double thickness)
    {
        var gradient = new LinearGradientBrush(
            BrandPalette.BrandOrange,
            BrandPalette.BrandLime,
            new Point(0, 0),
            new Point(1, 0));

        context.DrawRoundedRectangle(
            gradient,
            null,
            new Rect(centerX - (width / 2.0), top, width, thickness),
            thickness / 2.0,
            thickness / 2.0);
    }

    /// <summary>
    /// Builds a piece of text with the face of the brand.
    /// </summary>
    /// <param name="text">The text to write.</param>
    /// <param name="typeface">The face of the text.</param>
    /// <param name="fontSize">The size of the text, in pixels.</param>
    /// <param name="color">The color of the text.</param>
    /// <returns>The text, ready to be drawn.</returns>
    private static FormattedText BuildText(string text, Typeface typeface, double fontSize, Color color)
    {
        var formatted = new FormattedText(
            text,
            CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight,
            typeface,
            fontSize,
            new SolidColorBrush(color),
            96.0)
        {
            MaxTextWidth = 4000,
            MaxTextHeight = 4000,
            Trimming = TextTrimming.None,
        };

        return formatted;
    }

    /// <summary>
    /// Encodes a visual as a PNG file.
    /// </summary>
    /// <param name="visual">The visual to encode.</param>
    /// <param name="width">The width of the image, in pixels.</param>
    /// <param name="height">The height of the image, in pixels.</param>
    /// <returns>The bytes of the PNG file.</returns>
    private static byte[] EncodePng(DrawingVisual visual, int width, int height)
    {
        var target = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        target.Render(visual);
        target.Freeze();

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(target));

        using var stream = new MemoryStream();
        encoder.Save(stream);

        return stream.ToArray();
    }
}
