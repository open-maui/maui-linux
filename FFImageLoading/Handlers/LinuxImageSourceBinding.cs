// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using FFImageLoading.Maui;
using FFImageLoading.Work;
using Microsoft.Maui.Controls;

namespace Microsoft.Maui.Platform.Linux.FFImageLoading.Handlers;

/// <summary>
/// A MAUI or FFImageLoading image source as FFImageLoading loads it (its
/// <see cref="IImageSourceBinding"/>), as the Windows build's ImageSourceBinding maps them:
/// a URI is a URL, a file is a path when it exists as one and otherwise an app resource, a
/// stream is a stream, and FFImageLoading's embedded-resource, data-URL and vector sources
/// are theirs (a vector source with no size takes the view's).
/// </summary>
public sealed class LinuxImageSourceBinding : IImageSourceBinding
{
    public LinuxImageSourceBinding(ImageSourceType imageSourceType, string path)
    {
        ImageSourceType = imageSourceType;
        Path = path;
    }

    public LinuxImageSourceBinding(Func<CancellationToken, Task<Stream>> stream)
    {
        ImageSourceType = ImageSourceType.Stream;
        Stream = stream;
    }

    public ImageSourceType ImageSourceType { get; }

    public string Path { get; } = string.Empty;

    public Func<CancellationToken, Task<Stream>> Stream { get; } = null!;

    /// <summary>The binding for <paramref name="source"/>; null for no source or an empty one.</summary>
    public static LinuxImageSourceBinding? From(ImageSource? source, CachedImage? element = null)
    {
        switch (source)
        {
            case null:
                return null;
            case UriImageSource uri:
                var url = uri.Uri?.OriginalString;
                return string.IsNullOrWhiteSpace(url) ? null : new LinuxImageSourceBinding(ImageSourceType.Url, url);
            case FileImageSource file:
                if (string.IsNullOrWhiteSpace(file.File))
                    return null;
                return System.IO.Path.IsPathRooted(file.File) && File.Exists(file.File)
                    ? new LinuxImageSourceBinding(ImageSourceType.Filepath, file.File)
                    : new LinuxImageSourceBinding(ImageSourceType.ApplicationBundle, file.File);
            case StreamImageSource stream:
                return stream.Stream == null ? null : new LinuxImageSourceBinding(stream.Stream);
            case EmbeddedResourceImageSource embedded:
                var resource = embedded.Uri?.OriginalString;
                return string.IsNullOrWhiteSpace(resource) ? null : new LinuxImageSourceBinding(ImageSourceType.EmbeddedResource, resource);
            case DataUrlImageSource dataUrl:
                return string.IsNullOrWhiteSpace(dataUrl.DataUrl) ? null : new LinuxImageSourceBinding(ImageSourceType.Url, dataUrl.DataUrl);
            case IVectorImageSource vector:
                if (element != null && vector.VectorWidth == 0 && vector.VectorHeight == 0)
                    SizeFromView(vector, element);
                return From(vector.ImageSource, element);
            default:
                throw new NotSupportedException($"ImageSource type not supported: {source.GetType().FullName}");
        }
    }

    // As the Windows build: the view's size, else its requested size, else its minimum, in logical units.
    private static void SizeFromView(IVectorImageSource vector, CachedImage element)
    {
        static bool Usable(double v) => v > 0d && !double.IsInfinity(v);
        if (Usable(element.Height)) { vector.UseDipUnits = true; vector.VectorHeight = (int)element.Height; }
        else if (Usable(element.Width)) { vector.UseDipUnits = true; vector.VectorWidth = (int)element.Width; }
        else if (Usable(element.HeightRequest)) { vector.UseDipUnits = true; vector.VectorHeight = (int)element.HeightRequest; }
        else if (Usable(element.WidthRequest)) { vector.UseDipUnits = true; vector.VectorWidth = (int)element.WidthRequest; }
        else if (Usable(element.MinimumHeightRequest)) { vector.UseDipUnits = true; vector.VectorHeight = (int)element.MinimumHeightRequest; }
        else if (Usable(element.MinimumWidthRequest)) { vector.UseDipUnits = true; vector.VectorWidth = (int)element.MinimumWidthRequest; }
    }

    public override bool Equals(object? obj) =>
        obj is LinuxImageSourceBinding other && ImageSourceType == other.ImageSourceType && Path == other.Path && ReferenceEquals(Stream, other.Stream);

    public override int GetHashCode() => HashCode.Combine(ImageSourceType, Path, Stream);
}
