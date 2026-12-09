// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using FFImageLoading;
using FFImageLoading.Decoders;
using FFImageLoading.Work;
using Microsoft.Maui.Platform.Linux.FFImageLoading.Work;
using SkiaSharp;

namespace Microsoft.Maui.Platform.Linux.FFImageLoading.Decoders;

/// <summary>
/// Decodes an image with SkiaSharp's codec (PNG, JPEG, GIF, WebP, BMP, ICO, WBMP, and HEIF
/// where libskia has it): every frame of an animated GIF or WebP (with AnimateGifs on), turned upright by its EXIF
/// orientation, and downsampled as FFImageLoading's Windows decoder does it (aspect kept,
/// the smaller ratio when both sides are given; larger only with AllowUpscale).
/// </summary>
public sealed class SkiaDecoder : IDecoder<SKBitmap>
{
    private readonly IImageService _imageService;

    public SkiaDecoder(IImageService imageService) => _imageService = imageService;

    public Task<IDecodedImage<SKBitmap>> DecodeAsync(Stream stream, string path, ImageSourceType sourceType, ImageInformation imageInformation, TaskParameter parameters)
    {
        ArgumentNullException.ThrowIfNull(stream);

        if (!stream.CanSeek)
        {
            var copy = new MemoryStream();
            stream.CopyTo(copy);
            copy.Position = 0;
            stream = copy;
        }

        using var codec = SKCodec.Create(stream) ?? throw new BadImageFormatException($"Cannot decode image: {path}");
        var info = codec.Info;
        var origin = codec.EncodedOrigin;
        var target = TargetSize(info.Width, info.Height, origin, parameters);

        var decoded = new SkiaDecodedImage();
        // Every frame only when FFImageLoading animates GIFs (Configuration.AnimateGifs, on by default).
        if (codec.FrameCount > 1 && _imageService.Configuration.AnimateGifs)
        {
            var frames = new List<IAnimatedImage<SKBitmap>>(codec.FrameCount);
            for (int i = 0; i < codec.FrameCount; i++)
            {
                // Without a prior frame, Skia decodes the frames this one builds on first.
                var full = new SKBitmap(info.WithColorType(SKImageInfo.PlatformColorType).WithAlphaType(SKAlphaType.Premul));
                codec.GetPixels(full.Info, full.GetPixels(), new SKCodecOptions(i));
                int delay = codec.FrameInfo[i].Duration;
                frames.Add(new SkiaAnimatedFrame { Image = Finish(full, origin, target), Delay = delay > 0 ? delay : 100 });
            }
            decoded.IsAnimated = true;
            decoded.AnimatedImages = frames.ToArray();
            decoded.Image = frames[0].Image;
        }
        else
        {
            var full = SKBitmap.Decode(codec, info.WithColorType(SKImageInfo.PlatformColorType).WithAlphaType(SKAlphaType.Premul))
                ?? throw new BadImageFormatException($"Cannot decode image: {path}");
            decoded.Image = Finish(full, origin, target);
        }

        var upright = Upright(info.Width, info.Height, origin);
        FFInternals.SetOriginalSize(imageInformation, upright.Width, upright.Height);
        FFInternals.SetCurrentSize(imageInformation, decoded.Image.Width, decoded.Image.Height);

        return Task.FromResult<IDecodedImage<SKBitmap>>(decoded);
    }

    /// <summary>The size to downsample to, upright; null to keep the decoded size.</summary>
    private SKSizeI? TargetSize(int width, int height, SKEncodedOrigin origin, TaskParameter parameters)
    {
        var size = parameters.DownSampleSize;
        if (size == null || (size.Item1 <= 0 && size.Item2 <= 0))
            return null;

        int w = size.Item1, h = size.Item2;
        if (parameters.DownSampleUseDipUnits)
        {
            w = _imageService.DpToPixels(w, parameters.Scale);
            h = _imageService.DpToPixels(h, parameters.Scale);
        }

        var upright = Upright(width, height, origin);
        bool allowUpscale = parameters.AllowUpscale ?? _imageService.Configuration.AllowUpscale;
        if (!((h > 0 && upright.Height > h) || (w > 0 && upright.Width > w) || allowUpscale))
            return null;

        double widthRatio = (double)w / upright.Width;
        double heightRatio = (double)h / upright.Height;
        double ratio = w <= 0 ? heightRatio : h <= 0 ? widthRatio : Math.Min(widthRatio, heightRatio);
        if (ratio <= 0)
            return null;

        return new SKSizeI(
            Math.Max(1, (int)Math.Floor(upright.Width * ratio)),
            Math.Max(1, (int)Math.Floor(upright.Height * ratio)));
    }

    private static SKSizeI Upright(int width, int height, SKEncodedOrigin origin) =>
        SwapsSides(origin) ? new SKSizeI(height, width) : new SKSizeI(width, height);

    private static bool SwapsSides(SKEncodedOrigin origin) =>
        origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;

    /// <summary>Turns a decoded bitmap upright and scales it to the target size; disposes the input when it replaces it.</summary>
    private static SKBitmap Finish(SKBitmap bitmap, SKEncodedOrigin origin, SKSizeI? target)
    {
        if (origin == SKEncodedOrigin.TopLeft && target == null)
            return bitmap;

        var upright = Upright(bitmap.Width, bitmap.Height, origin);
        var size = target ?? upright;
        var result = new SKBitmap(new SKImageInfo(size.Width, size.Height, bitmap.ColorType, SKAlphaType.Premul));
        using (var canvas = new SKCanvas(result))
        using (var image = SKImage.FromBitmap(bitmap))
        {
            canvas.Clear(SKColors.Transparent);
            canvas.Scale((float)size.Width / upright.Width, (float)size.Height / upright.Height);
            ApplyOrigin(canvas, origin, bitmap.Width, bitmap.Height);
            canvas.DrawImage(image, 0, 0, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        }
        bitmap.Dispose();
        return result;
    }

    /// <summary>The transform that draws an image stored in <paramref name="origin"/> order upright.</summary>
    private static void ApplyOrigin(SKCanvas canvas, SKEncodedOrigin origin, int width, int height)
    {
        switch (origin)
        {
            case SKEncodedOrigin.TopRight: // mirrored horizontally
                canvas.Translate(width, 0);
                canvas.Scale(-1, 1);
                break;
            case SKEncodedOrigin.BottomRight: // rotated 180
                canvas.Translate(width, height);
                canvas.RotateDegrees(180);
                break;
            case SKEncodedOrigin.BottomLeft: // mirrored vertically
                canvas.Translate(0, height);
                canvas.Scale(1, -1);
                break;
            case SKEncodedOrigin.LeftTop: // transpose: (x, y) to (y, x)
                canvas.RotateDegrees(90);
                canvas.Scale(1, -1);
                break;
            case SKEncodedOrigin.RightTop: // rotated 90
                canvas.Translate(height, 0);
                canvas.RotateDegrees(90);
                break;
            case SKEncodedOrigin.RightBottom: // transverse: (x, y) to (h - y, w - x)
                canvas.Translate(height, width);
                canvas.RotateDegrees(90);
                canvas.Scale(-1, 1);
                break;
            case SKEncodedOrigin.LeftBottom: // rotated 270
                canvas.Translate(0, width);
                canvas.RotateDegrees(270);
                break;
        }
    }
}
