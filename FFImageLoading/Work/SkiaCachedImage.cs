// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using FFImageLoading;
using FFImageLoading.Work;
using SkiaSharp;

namespace Microsoft.Maui.Platform.Linux.FFImageLoading.Work;

/// <summary>
/// A loaded image, as FFImageLoading's memory cache keeps it and its views show it: the
/// bitmap and, for an animated GIF, every frame with its duration (the bitmap is the first).
/// The cache shares it between views, so no view disposes it.
/// </summary>
public sealed class SkiaCachedImage
{
    public SkiaCachedImage(SKBitmap bitmap, IReadOnlyList<(SKBitmap Bitmap, int Duration)>? frames = null)
    {
        Bitmap = bitmap;
        Frames = frames is { Count: > 1 } ? frames : null;
    }

    /// <summary>The image, or the first frame of an animated one.</summary>
    public SKBitmap Bitmap { get; }

    /// <summary>The frames of an animated image with their durations in milliseconds; null for a still one.</summary>
    public IReadOnlyList<(SKBitmap Bitmap, int Duration)>? Frames { get; }

    /// <summary>The bytes the image holds, as the memory cache counts them.</summary>
    public long ByteCount => Frames?.Sum(f => (long)f.Bitmap.ByteCount) ?? Bitmap.ByteCount;
}

/// <summary>
/// A bitmap as FFImageLoading's <see cref="IBitmap"/>, the type a transformation receives:
/// a custom <c>ITransformation</c> on Linux reads and returns one of these.
/// </summary>
public sealed class SkiaBitmapHolder : IBitmap
{
    public SkiaBitmapHolder(SKBitmap bitmap) => Bitmap = bitmap;

    /// <summary>The pixels, premultiplied RGBA or BGRA (the platform's native order).</summary>
    public SKBitmap Bitmap { get; }

    public int Width => Bitmap.Width;

    public int Height => Bitmap.Height;
}

/// <summary>A decoded image as FFImageLoading's pipeline passes it on (its own type is internal).</summary>
internal sealed class SkiaDecodedImage : IDecodedImage<SKBitmap>
{
    public bool IsAnimated { get; set; }

    public SKBitmap Image { get; set; } = null!;

    public IAnimatedImage<SKBitmap>[] AnimatedImages { get; set; } = Array.Empty<IAnimatedImage<SKBitmap>>();
}

/// <summary>One frame of a decoded animated image (FFImageLoading's own type is internal).</summary>
internal sealed class SkiaAnimatedFrame : IAnimatedImage<SKBitmap>
{
    public int Delay { get; set; }

    public SKBitmap Image { get; set; } = null!;
}
