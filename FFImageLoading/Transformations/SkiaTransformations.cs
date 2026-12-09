// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using FFImageLoading.Transformations;
using FFImageLoading.Work;
using Microsoft.Maui.Platform.Linux.FFImageLoading.Work;
using SkiaSharp;

namespace Microsoft.Maui.Platform.Linux.FFImageLoading.Transformations;

/// <summary>
/// FFImageLoading's transformations on Skia. The platform-neutral build defines them (so
/// XAML and code that use them compile) with a <c>Transform</c> that returns its input; this
/// applies each one by its type and properties, with the geometry and colour arithmetic of
/// FFImageLoading's Windows build. Any other <see cref="ITransformation"/> is called with a
/// <see cref="SkiaBitmapHolder"/> and may return one.
/// </summary>
public static class SkiaTransformations
{
    /// <summary>
    /// Applies <paramref name="transformation"/> to <paramref name="bitmap"/>. Returns the
    /// result, which may be the input; an input it replaces is not disposed (the caller owns it).
    /// </summary>
    public static SKBitmap Apply(ITransformation transformation, SKBitmap bitmap, string path, ImageSourceType sourceType, bool isPlaceholder, string key)
    {
        switch (transformation)
        {
            case CircleTransformation c:
                return Rounded(bitmap, 0, 1d, 1d, c.BorderSize, c.BorderHexColor);
            case RoundedTransformation r:
                return Rounded(bitmap, r.Radius, r.CropWidthRatio, r.CropHeightRatio, r.BorderSize, r.BorderHexColor);
            case CornersTransformation c:
                return Corners(bitmap, c.TopLeftCornerSize, c.TopRightCornerSize, c.BottomLeftCornerSize, c.BottomRightCornerSize,
                    c.CornersTransformType, c.CropWidthRatio, c.CropHeightRatio);
            case CropTransformation c:
                return Crop(bitmap, c.ZoomFactor, c.XOffset, c.YOffset, c.CropWidthRatio, c.CropHeightRatio);
            case FlipTransformation f:
                return Flip(bitmap, f.FlipType);
            case RotateTransformation r:
                return Rotate(bitmap, r.Degrees, r.CCW, r.Resize);
            case BlurredTransformation b:
                return Blur(bitmap, b.Radius);
            case GrayscaleTransformation:
                return ColorSpace(bitmap, FFColorMatrix.GrayscaleColorMatrix);
            case SepiaTransformation:
                return ColorSpace(bitmap, FFColorMatrix.SepiaColorMatrix);
            case TintTransformation t:
                return t.EnableSolidColor
                    ? ReplaceColor(bitmap, t.R, t.G, t.B, t.A)
                    : ColorSpace(bitmap, FFColorMatrix.ColorToTintMatrix(t.R, t.G, t.B, t.A));
            case ColorSpaceTransformation c:
                return ColorSpace(bitmap, c.RGBAWMatrix);
            case ColorFillTransformation f:
                return ColorFill(bitmap, f.HexColor);
            default:
                var result = transformation.Transform(new SkiaBitmapHolder(bitmap), path, sourceType, isPlaceholder, key);
                return (result as SkiaBitmapHolder)?.Bitmap ?? bitmap;
        }
    }

    // ---- geometry -------------------------------------------------------------------

    /// <summary>The centred area of the ratio cropWidth:cropHeight (FFImageLoading's crop-to-ratio).</summary>
    private static SKRectI RatioArea(int width, int height, double cropWidthRatio, double cropHeightRatio)
    {
        if (cropWidthRatio <= 0 || cropHeightRatio <= 0)
            return new SKRectI(0, 0, width, height);
        double desiredWidth = width, desiredHeight = height;
        double desiredRatio = cropWidthRatio / cropHeightRatio;
        double currentRatio = (double)width / height;
        if (currentRatio > desiredRatio)
            desiredWidth = cropWidthRatio * height / cropHeightRatio;
        else if (currentRatio < desiredRatio)
            desiredHeight = cropHeightRatio * width / cropWidthRatio;
        int x = (int)((width - desiredWidth) / 2), y = (int)((height - desiredHeight) / 2);
        return SKRectI.Create(x, y, Math.Max(1, (int)desiredWidth), Math.Max(1, (int)desiredHeight));
    }

    private static SKBitmap NewLike(SKBitmap source, int width, int height) =>
        new(new SKImageInfo(width, height, source.ColorType == SKColorType.Unknown ? SKImageInfo.PlatformColorType : source.ColorType, SKAlphaType.Premul));

    private static readonly SKSamplingOptions s_sampling = new(SKFilterMode.Linear, SKMipmapMode.None);

    /// <summary>
    /// RoundedTransformation and CircleTransformation: cropped to the ratio, corners of radius
    /// (0: a circle or ellipse; otherwise <c>radius * (w + h) / 2 / 500</c>, as on Windows),
    /// and a border of <paramref name="borderSize"/> pixels in <paramref name="borderHexColor"/>.
    /// </summary>
    public static SKBitmap Rounded(SKBitmap source, double radius, double cropWidthRatio, double cropHeightRatio, double borderSize, string? borderHexColor)
    {
        var area = RatioArea(source.Width, source.Height, cropWidthRatio, cropHeightRatio);
        int w = area.Width, h = area.Height;
        float rad = radius == 0 ? Math.Min(w, h) / 2f : (float)(radius * (w + h) / 2 / 500);

        var result = NewLike(source, w, h);
        using var canvas = new SKCanvas(result);
        canvas.Clear(SKColors.Transparent);
        var rect = new SKRect(0, 0, w, h);
        using (var builder = new SKPathBuilder())
        {
            builder.AddRoundRect(rect, rad, rad);
            using var clip = builder.Detach();
            canvas.ClipPath(clip, antialias: true);
        }
        using (var image = SKImage.FromBitmap(source))
            canvas.DrawImage(image, area, rect, s_sampling, null);

        if (borderSize > 0 && TryParseColor(borderHexColor, out var borderColor))
        {
            float half = (float)borderSize / 2f;
            using var paint = new SKPaint { Style = SKPaintStyle.Stroke, StrokeWidth = (float)borderSize, Color = borderColor, IsAntialias = true };
            var inset = SKRect.Inflate(rect, -half, -half);
            canvas.DrawRoundRect(inset, Math.Max(0, rad - half), Math.Max(0, rad - half), paint);
        }
        return result;
    }

    /// <summary>
    /// CornersTransformation: cropped to the ratio, each corner cut diagonally or rounded (by
    /// the type's flags) at <c>size * (w + h) / 2 / 100</c>, as on Windows.
    /// </summary>
    public static SKBitmap Corners(SKBitmap source, double topLeft, double topRight, double bottomLeft, double bottomRight,
        CornerTransformType type, double cropWidthRatio, double cropHeightRatio)
    {
        var area = RatioArea(source.Width, source.Height, cropWidthRatio, cropHeightRatio);
        int w = area.Width, h = area.Height;
        float unit = (w + h) / 2f / 100f;
        float tl = (float)topLeft * unit, tr = (float)topRight * unit, bl = (float)bottomLeft * unit, br = (float)bottomRight * unit;

        using var builder = new SKPathBuilder();
        bool started = false;
        void To(SKPoint point)
        {
            if (started) builder.LineTo(point); else builder.MoveTo(point);
            started = true;
        }
        void Corner(float size, bool rounded, bool cut, SKPoint corner, SKPoint along1, SKPoint along2)
        {
            // along1: the point on the side reached first going clockwise; along2: the next side.
            if (size <= 0 || (!rounded && !cut))
            {
                To(corner);
                return;
            }
            To(along1);
            if (rounded)
                builder.ArcTo(corner, along2, size);
            else
                builder.LineTo(along2);
        }

        Corner(tl, type.HasFlag(CornerTransformType.TopLeftRounded), type.HasFlag(CornerTransformType.TopLeftCut),
            new SKPoint(0, 0), new SKPoint(0, tl), new SKPoint(tl, 0));
        Corner(tr, type.HasFlag(CornerTransformType.TopRightRounded), type.HasFlag(CornerTransformType.TopRightCut),
            new SKPoint(w, 0), new SKPoint(w - tr, 0), new SKPoint(w, tr));
        Corner(br, type.HasFlag(CornerTransformType.BottomRightRounded), type.HasFlag(CornerTransformType.BottomRightCut),
            new SKPoint(w, h), new SKPoint(w, h - br), new SKPoint(w - br, h));
        Corner(bl, type.HasFlag(CornerTransformType.BottomLeftRounded), type.HasFlag(CornerTransformType.BottomLeftCut),
            new SKPoint(0, h), new SKPoint(bl, h), new SKPoint(0, h - bl));
        builder.Close();
        using var path = builder.Detach();

        var result = NewLike(source, w, h);
        using var canvas = new SKCanvas(result);
        canvas.Clear(SKColors.Transparent);
        canvas.ClipPath(path, antialias: true);
        using var image = SKImage.FromBitmap(source);
        canvas.DrawImage(image, area, new SKRect(0, 0, w, h), s_sampling, null);
        return result;
    }

    /// <summary>CropTransformation: the ratio's area, zoomed by ZoomFactor, offset by XOffset/YOffset (fractions of it), as on Windows.</summary>
    public static SKBitmap Crop(SKBitmap source, double zoomFactor, double xOffset, double yOffset, double cropWidthRatio, double cropHeightRatio)
    {
        double sourceWidth = source.Width, sourceHeight = source.Height;
        double desiredWidth = sourceWidth, desiredHeight = sourceHeight;
        if (cropWidthRatio > 0 && cropHeightRatio > 0)
        {
            double desiredRatio = cropWidthRatio / cropHeightRatio;
            double currentRatio = sourceWidth / sourceHeight;
            if (currentRatio > desiredRatio)
                desiredWidth = cropWidthRatio * sourceHeight / cropHeightRatio;
            else if (currentRatio < desiredRatio)
                desiredHeight = cropHeightRatio * sourceWidth / cropWidthRatio;
        }
        xOffset *= desiredWidth;
        yOffset *= desiredHeight;
        if (zoomFactor > 0)
        {
            desiredWidth /= zoomFactor;
            desiredHeight /= zoomFactor;
        }
        double cropX = (sourceWidth - desiredWidth) / 2 + xOffset;
        double cropY = (sourceHeight - desiredHeight) / 2 + yOffset;
        cropX = Math.Clamp(cropX, 0, Math.Max(0, sourceWidth - desiredWidth));
        cropY = Math.Clamp(cropY, 0, Math.Max(0, sourceHeight - desiredHeight));

        int width = Math.Max(1, (int)desiredWidth), height = Math.Max(1, (int)desiredHeight);
        var result = NewLike(source, width, height);
        using var canvas = new SKCanvas(result);
        canvas.Clear(SKColors.Transparent);
        using var image = SKImage.FromBitmap(source);
        canvas.DrawImage(image, SKRect.Create((float)cropX, (float)cropY, width, height), new SKRect(0, 0, width, height), s_sampling, null);
        return result;
    }

    /// <summary>FlipTransformation: mirrored horizontally or vertically.</summary>
    public static SKBitmap Flip(SKBitmap source, FlipType type)
    {
        var result = NewLike(source, source.Width, source.Height);
        using var canvas = new SKCanvas(result);
        canvas.Clear(SKColors.Transparent);
        if (type == FlipType.Horizontal)
        {
            canvas.Translate(source.Width, 0);
            canvas.Scale(-1, 1);
        }
        else
        {
            canvas.Translate(0, source.Height);
            canvas.Scale(1, -1);
        }
        using var image = SKImage.FromBitmap(source);
        canvas.DrawImage(image, 0, 0, s_sampling, null);
        return result;
    }

    /// <summary>
    /// RotateTransformation: clockwise (CCW: counter-clockwise) about the centre; with Resize
    /// the bitmap grows to hold the whole rotated image, otherwise it keeps its size, as on Windows.
    /// </summary>
    public static SKBitmap Rotate(SKBitmap source, double degrees, bool ccw, bool resize)
    {
        if (degrees == 0 || degrees % 360 == 0)
            return source;
        if (ccw)
            degrees = 360d - degrees;

        int width = source.Width, height = source.Height;
        if (resize && degrees % 180 != 0)
        {
            double rad = degrees * Math.PI / 180;
            int newWidth = (int)Math.Ceiling(Math.Abs(Math.Sin(rad) * height) + Math.Abs(Math.Cos(rad) * width));
            int newHeight = (int)Math.Ceiling(Math.Abs(Math.Sin(rad) * width) + Math.Abs(Math.Cos(rad) * height));
            width = newWidth;
            height = newHeight;
        }

        var result = NewLike(source, width, height);
        using var canvas = new SKCanvas(result);
        canvas.Clear(SKColors.Transparent);
        canvas.Translate(width / 2f, height / 2f);
        canvas.RotateDegrees((float)degrees);
        canvas.Translate(-source.Width / 2f, -source.Height / 2f);
        using var image = SKImage.FromBitmap(source);
        canvas.DrawImage(image, 0, 0, s_sampling, null);
        return result;
    }

    /// <summary>BlurredTransformation: a Gaussian blur whose extent matches the Windows box blur's radius.</summary>
    public static SKBitmap Blur(SKBitmap source, double radius)
    {
        if (radius <= 0)
            return source;
        float sigma = (float)radius / 2f;
        var result = NewLike(source, source.Width, source.Height);
        using var canvas = new SKCanvas(result);
        canvas.Clear(SKColors.Transparent);
        using var filter = SKImageFilter.CreateBlur(sigma, sigma, SKShaderTileMode.Clamp);
        using var paint = new SKPaint { ImageFilter = filter };
        using var image = SKImage.FromBitmap(source);
        canvas.DrawImage(image, 0, 0, s_sampling, paint);
        return result;
    }

    // ---- colour ---------------------------------------------------------------------

    /// <summary>
    /// ColorSpaceTransformation (and Grayscale, Sepia, Tint): FFImageLoading's 5x5 RGBAW matrix
    /// applied to each unpremultiplied 0-255 pixel, as on Windows:
    /// <c>R' = R*m[0][0] + G*m[1][0] + B*m[2][0] + A*m[3][0] + m[4][0]</c>, and so on.
    /// </summary>
    public static SKBitmap ColorSpace(SKBitmap source, float[][]? matrix)
    {
        if (matrix == null || matrix.Length < 5)
            return source;
        return MapPixels(source, (ref byte r, ref byte g, ref byte b, ref byte a) =>
        {
            int R = r, G = g, B = b, A = a;
            r = Clamp(R * matrix[0][0] + G * matrix[1][0] + B * matrix[2][0] + A * matrix[3][0] + matrix[4][0]);
            g = Clamp(R * matrix[0][1] + G * matrix[1][1] + B * matrix[2][1] + A * matrix[3][1] + matrix[4][1]);
            b = Clamp(R * matrix[0][2] + G * matrix[1][2] + B * matrix[2][2] + A * matrix[3][2] + matrix[4][2]);
            a = Clamp(R * matrix[0][3] + G * matrix[1][3] + B * matrix[2][3] + A * matrix[3][3] + matrix[4][3]);
        });
    }

    /// <summary>TintTransformation with EnableSolidColor: each pixel pulled toward the colour, as on Windows.</summary>
    public static SKBitmap ReplaceColor(SKBitmap source, int r, int g, int b, int a)
    {
        float percentage = a / 255f;
        float left = 1 - percentage;
        int rMin = (int)(r - r * left), gMin = (int)(g - g * left), bMin = (int)(b - b * left);
        int rMax = (int)(r + r * left), gMax = (int)(g + g * left), bMax = (int)(b + b * left);
        return MapPixels(source, (ref byte pr, ref byte pg, ref byte pb, ref byte pa) =>
        {
            int rNew = (int)(pr + (255 - pr) * (percentage * r / 255));
            int gNew = (int)(pg + (255 - pg) * (percentage * g / 255));
            int bNew = (int)(pb + (255 - pb) * (percentage * b / 255));
            pr = Clamp(Math.Min(Math.Max(rMin, rNew), rMax));
            pg = Clamp(Math.Min(Math.Max(gMin, gNew), gMax));
            pb = Clamp(Math.Min(Math.Max(bMin, bNew), bMax));
        });
    }

    /// <summary>ColorFillTransformation: the image composited over the colour, fully opaque, as on Windows.</summary>
    public static SKBitmap ColorFill(SKBitmap source, string? hexColor)
    {
        if (!TryParseColor(hexColor, out var back))
            back = SKColors.Black;
        return MapPixels(source, (ref byte r, ref byte g, ref byte b, ref byte a) =>
        {
            float amount = a / 255f;
            r = (byte)(r * amount + back.Red * (1 - amount));
            g = (byte)(g * amount + back.Green * (1 - amount));
            b = (byte)(b * amount + back.Blue * (1 - amount));
            a = 255;
        });
    }

    private delegate void PixelMap(ref byte r, ref byte g, ref byte b, ref byte a);

    /// <summary>Runs <paramref name="map"/> on each pixel in unpremultiplied RGBA; returns a new premultiplied bitmap.</summary>
    private static SKBitmap MapPixels(SKBitmap source, PixelMap map)
    {
        var unpremul = new SKImageInfo(source.Width, source.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
        using var work = new SKBitmap(unpremul);
        using (var image = SKImage.FromBitmap(source))
            image.ReadPixels(unpremul, work.GetPixels(), work.RowBytes, 0, 0);

        var pixels = work.GetPixelSpan();
        int rowBytes = work.RowBytes;
        for (int y = 0; y < source.Height; y++)
        {
            var row = pixels.Slice(y * rowBytes, source.Width * 4);
            for (int i = 0; i < row.Length; i += 4)
            {
                byte r = row[i], g = row[i + 1], b = row[i + 2], a = row[i + 3];
                map(ref r, ref g, ref b, ref a);
                row[i] = r; row[i + 1] = g; row[i + 2] = b; row[i + 3] = a;
            }
        }

        var result = NewLike(source, source.Width, source.Height);
        using (var image = SKImage.FromBitmap(work))
            image.ReadPixels(result.Info, result.GetPixels(), result.RowBytes, 0, 0);
        return result;
    }

    private static byte Clamp(float value) => (byte)Math.Clamp((int)value, 0, 255);

    private static byte Clamp(int value) => (byte)Math.Clamp(value, 0, 255);

    /// <summary>FFImageLoading's hex colours: #RGB, #RRGGBB or #AARRGGBB.</summary>
    internal static bool TryParseColor(string? hex, out SKColor color)
    {
        color = default;
        return !string.IsNullOrWhiteSpace(hex) && SKColor.TryParse(hex.Trim(), out color);
    }
}
