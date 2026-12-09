// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.CompilerServices;
using FFImageLoading;
using FFImageLoading.Cache;
using FFImageLoading.Config;
using FFImageLoading.Decoders;
using FFImageLoading.Helpers;
using FFImageLoading.Work;
using Microsoft.Maui.Platform.Linux.FFImageLoading.Cache;
using Microsoft.Maui.Platform.Linux.FFImageLoading.Decoders;
using Microsoft.Maui.Platform.Linux.FFImageLoading.Transformations;
using Microsoft.Maui.Platform.Linux.FFImageLoading.Work;
using SkiaSharp;

namespace Microsoft.Maui.Platform.Linux.FFImageLoading;

/// <summary>
/// FFImageLoading's image service on Linux (its <c>IImageService</c>, which the
/// platform-neutral build does not have): FFImageLoading's own loading pipeline, work
/// scheduler, download and disk caches, with Skia decoding, transformations and a memory
/// cache of <see cref="SkiaCachedImage"/>. Registered by <c>UseLinuxFFImageLoading()</c>.
/// </summary>
public sealed class SkiaImageService : ImageServiceBase<SkiaCachedImage>
{
    private static readonly ConditionalWeakTable<object, IImageLoaderTask> s_viewTasks = new();
    private readonly SkiaMemoryCache _memoryCache;

    public SkiaImageService(
        IConfiguration configuration,
        IMD5Helper md5Helper,
        IMiniLogger miniLogger,
        IPlatformPerformance platformPerformance,
        IMainThreadDispatcher mainThreadDispatcher,
        IDataResolverFactory dataResolverFactory,
        IDiskCache diskCache,
        IDownloadCache downloadCache,
        IWorkScheduler workScheduler)
        : base(configuration, md5Helper, miniLogger, platformPerformance, mainThreadDispatcher, dataResolverFactory, diskCache, downloadCache, workScheduler)
    {
        _memoryCache = new SkiaMemoryCache(configuration);
    }

    public override IMemoryCache<SkiaCachedImage> MemoryCache => _memoryCache;

    protected override void PlatformSpecificConfiguration(IConfiguration configuration)
    {
        base.PlatformSpecificConfiguration(configuration);
        // As on Windows: views are set, and the Success/Error/Finish events raised, on the UI thread.
        configuration.ClearMemoryCacheOnOutOfMemory = false;
        configuration.ExecuteCallbacksOnUIThread = true;
    }

    /// <summary>A load that shows its image in <paramref name="target"/>.</summary>
    public IImageLoaderTask CreateTask<TImageView>(TaskParameter parameters, ITarget<SkiaCachedImage, TImageView> target) where TImageView : class
        => new SkiaImageLoaderTask<TImageView>(this, target, parameters);

    public override IImageLoaderTask CreateTask(TaskParameter parameters)
        => new SkiaImageLoaderTask<object>(this, null, parameters);

    protected override void SetTaskForTarget(IImageLoaderTask currentTask)
    {
        var view = currentTask?.Target?.TargetControl;
        if (view == null)
            return;
        lock (s_viewTasks)
        {
            if (s_viewTasks.TryGetValue(view, out var existing))
            {
                CancelIfRunning(existing);
                s_viewTasks.Remove(view);
            }
            s_viewTasks.Add(view, currentTask!);
        }
    }

    public override void CancelWorkForView(object view)
    {
        lock (s_viewTasks)
        {
            if (s_viewTasks.TryGetValue(view, out var existing))
                CancelIfRunning(existing);
        }
    }

    private static void CancelIfRunning(IImageLoaderTask task)
    {
        try
        {
            if (!task.IsCancelled && !task.IsCompleted)
                task.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }
    }

    public override int DpToPixels(double dp, double scale) => (int)Math.Floor(dp * scale);

    public override double PixelsToDp(double px, double scale) => Math.Abs(px) < double.Epsilon ? 0d : Math.Floor(px / scale);
}

/// <summary>
/// One load on Linux: FFImageLoading's <c>ImageLoaderTask</c> with Skia decoding
/// (<see cref="SkiaDecoder"/>), transformations (<see cref="SkiaTransformations"/>) and the
/// view set on the UI thread.
/// </summary>
public sealed class SkiaImageLoaderTask<TImageView> : ImageLoaderTask<SKBitmap, SkiaCachedImage, TImageView> where TImageView : class
{
    public SkiaImageLoaderTask(IImageService imageService, ITarget<SkiaCachedImage, TImageView>? target, TaskParameter parameters)
        : base(imageService, target, parameters)
    {
        MemoryCache = ((SkiaImageService)imageService).MemoryCache;
    }

    protected override int DpiToPixels(int size, double scale) => ImageService.DpToPixels(size, scale);

    protected override IDecoder<SKBitmap> ResolveDecoder(ImageInformation.ImageType type) => new SkiaDecoder(ImageService);

    protected override Task<SKBitmap> TransformAsync(SKBitmap bitmap, IList<ITransformation> transformations, string path, ImageSourceType sourceType, bool isPlaceholder)
    {
        foreach (var transformation in transformations)
        {
            ThrowIfCancellationRequested();
            var old = bitmap;
            try
            {
                bitmap = SkiaTransformations.Apply(transformation, bitmap, path, sourceType, isPlaceholder, Key);
            }
            catch (Exception ex)
            {
                ImageService.Logger.Error($"Transformation failed: {transformation.Key}", ex);
                throw;
            }
            if (!ReferenceEquals(old, bitmap))
                old.Dispose();
        }
        return Task.FromResult(bitmap);
    }

    protected override Task<SkiaCachedImage> GenerateImageFromDecoderContainerAsync(IDecodedImage<SKBitmap> decoded, ImageInformation imageInformation, bool isPlaceholder)
    {
        if (decoded.IsAnimated && decoded.AnimatedImages is { Length: > 1 } frames)
            return Task.FromResult(new SkiaCachedImage(frames[0].Image, frames.Select(f => (f.Image, f.Delay)).ToList()));
        return Task.FromResult(new SkiaCachedImage(decoded.Image));
    }

    protected override async Task SetTargetAsync(SkiaCachedImage image, bool animated)
    {
        if (PlatformTarget == null)
            return;
        await ImageService.Dispatcher.PostAsync(() =>
        {
            ThrowIfCancellationRequested();
            PlatformTarget.Set(this, image, animated);
        }).ConfigureAwait(false);
    }
}
