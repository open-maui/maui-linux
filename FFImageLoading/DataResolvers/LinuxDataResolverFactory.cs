// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using FFImageLoading;
using FFImageLoading.Cache;
using FFImageLoading.Config;
using FFImageLoading.DataResolvers;
using FFImageLoading.Work;
using Microsoft.Maui.Platform.Linux.FFImageLoading.Work;
using Microsoft.Maui.Platform.Linux.Services;
using SkiaSharp;

namespace Microsoft.Maui.Platform.Linux.FFImageLoading.DataResolvers;

/// <summary>
/// Where FFImageLoading reads each kind of source on Linux: files and app resources from
/// disk (as OpenMaui's own image services find them), URLs through FFImageLoading's download
/// and disk caches, and streams, data URLs and embedded resources with its shared resolvers.
/// </summary>
public sealed class LinuxDataResolverFactory : IDataResolverFactory
{
    private readonly IConfiguration _configuration;
    private readonly IDownloadCache _downloadCache;

    public LinuxDataResolverFactory(IConfiguration configuration, IDownloadCache downloadCache)
    {
        _configuration = configuration;
        _downloadCache = downloadCache;
    }

    public IDataResolver GetResolver(string identifier, ImageSourceType sourceType, TaskParameter parameters) => sourceType switch
    {
        ImageSourceType.ApplicationBundle or ImageSourceType.CompiledResource => new AppResourceDataResolver(),
        ImageSourceType.Filepath => new FileDataResolver(),
        ImageSourceType.Url when !string.IsNullOrWhiteSpace(identifier) && identifier.StartsWith("data:", StringComparison.OrdinalIgnoreCase) => new DataUrlResolver(),
        ImageSourceType.Url => new UrlDataResolver(_configuration, _downloadCache),
        ImageSourceType.Stream => new StreamDataResolver(),
        ImageSourceType.EmbeddedResource => new EmbeddedResourceResolver(),
        _ => throw new NotSupportedException("Unknown type of ImageSource"),
    };
}

/// <summary>A file by its path (FFImageLoading's <c>Filepath</c> sources); a relative path is looked up as an app file.</summary>
public sealed class FileDataResolver : IDataResolver
{
    public Task<DataResolverResult> Resolve(string identifier, TaskParameter parameters, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var path = File.Exists(identifier) ? identifier : ImageFileResolver.ResolvePath(identifier);
        if (path == null)
            throw new FileNotFoundException(identifier);
        return Task.FromResult(AppResourceDataResolver.Open(identifier, path, LoadingResult.Disk, parameters));
    }
}

/// <summary>
/// An app's image by name (FFImageLoading's <c>ApplicationBundle</c> and <c>CompiledResource</c>
/// sources, what a MAUI FileImageSource like "dotnet_bot.png" is): the app's files first
/// (its folder, Resources/Images, Resources), the SVG a MAUI app ships for a PNG name on
/// Linux, then the app's embedded images, as OpenMaui's FileImageSourceService looks.
/// </summary>
public sealed class AppResourceDataResolver : IDataResolver
{
    public Task<DataResolverResult> Resolve(string identifier, TaskParameter parameters, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var path = ImageFileResolver.ResolvePath(identifier);
        if (path != null)
            return Task.FromResult(Open(identifier, path, LoadingResult.CompiledResource, parameters));

        var (stream, isSvg) = LinuxImageLoader.OpenEmbeddedResource(identifier);
        if (stream != null)
        {
            var information = new ImageInformation();
            FFInternals.SetPath(information, identifier);
            if (!isSvg)
                return Task.FromResult(new DataResolverResult(stream, LoadingResult.CompiledResource, information));
            using (stream)
            {
                var bitmap = LinuxImageLoader.RenderSvgStream(stream, SvgWidth(parameters), SvgHeight(parameters), (float)parameters.Scale)
                    ?? throw new BadImageFormatException(identifier);
                return Task.FromResult(Decoded(bitmap, LoadingResult.CompiledResource, information));
            }
        }

        throw new FileNotFoundException(identifier);
    }

    internal static DataResolverResult Open(string identifier, string path, LoadingResult result, TaskParameter parameters)
    {
        var information = new ImageInformation();
        FFInternals.SetPath(information, identifier);
        FFInternals.SetFilePath(information, path);

        if (path.EndsWith(".svg", StringComparison.OrdinalIgnoreCase))
        {
            // Rendered at the requested size (or the SVG's own), at the display's scale.
            var bitmap = LinuxImageLoader.RenderSvgFile(path, SvgWidth(parameters), SvgHeight(parameters), (float)parameters.Scale)
                ?? throw new BadImageFormatException(path);
            return Decoded(bitmap, result, information);
        }

        return new DataResolverResult(File.OpenRead(path), result, information);
    }

    private static double SvgWidth(TaskParameter parameters) => DownSampleDip(parameters)?.Width ?? 0;

    private static double SvgHeight(TaskParameter parameters) => DownSampleDip(parameters)?.Height ?? 0;

    /// <summary>The DownSample size in logical units, or null.</summary>
    private static (double Width, double Height)? DownSampleDip(TaskParameter parameters)
    {
        var size = parameters.DownSampleSize;
        if (size == null || (size.Item1 <= 0 && size.Item2 <= 0))
            return null;
        double scale = parameters.Scale > 0 ? parameters.Scale : 1;
        return parameters.DownSampleUseDipUnits ? (size.Item1, size.Item2) : (size.Item1 / scale, size.Item2 / scale);
    }

    private static DataResolverResult Decoded(SKBitmap bitmap, LoadingResult result, ImageInformation information)
    {
        FFInternals.SetOriginalSize(information, bitmap.Width, bitmap.Height);
        FFInternals.SetCurrentSize(information, bitmap.Width, bitmap.Height);
        return new DataResolverResult(new DecodedObject(bitmap), result, information);
    }

    /// <summary>An already-decoded image as FFImageLoading's pipeline takes it (its own type is internal).</summary>
    private sealed class DecodedObject : IDecodedImage<object>
    {
        public DecodedObject(SKBitmap bitmap) => Image = bitmap;

        public bool IsAnimated => false;

        public object Image { get; set; }

        public IAnimatedImage<object>[] AnimatedImages => Array.Empty<IAnimatedImage<object>>();
    }
}
