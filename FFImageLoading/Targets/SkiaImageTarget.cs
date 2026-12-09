// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using FFImageLoading;
using FFImageLoading.Work;
using Microsoft.Maui.Platform.Linux.FFImageLoading.Work;
using Microsoft.Maui.Platform.Linux.Services;

namespace Microsoft.Maui.Platform.Linux.FFImageLoading.Targets;

/// <summary>
/// Shows FFImageLoading's images in a <see cref="SkiaImage"/> (the view is held weakly, as
/// FFImageLoading's own targets hold theirs): the bitmap, or an animated image's frames,
/// faded in when the load asks for it and laid out again when InvalidateLayout is on.
/// </summary>
public sealed class SkiaImageTarget : Target<SkiaCachedImage, SkiaImage>
{
    private readonly WeakReference<SkiaImage> _view;
    private readonly Action? _layoutChanged;
    private readonly Func<float>? _opacity;

    /// <param name="view">The view the images are shown in.</param>
    /// <param name="layoutChanged">Run after a new image is set when the load invalidates layout (the handler re-measures its virtual view).</param>
    /// <param name="opacity">The opacity a fade-in ends at (the virtual view's); the view's own when null.</param>
    public SkiaImageTarget(SkiaImage view, Action? layoutChanged = null, Func<float>? opacity = null)
    {
        _view = new WeakReference<SkiaImage>(view);
        _layoutChanged = layoutChanged;
        _opacity = opacity;
    }

    public override SkiaImage Control => _view.TryGetTarget(out var view) ? view : null!;

    public override bool IsValid => Control != null;

    /// <summary>The image the view shows, as the target last set it.</summary>
    public SkiaCachedImage? Current { get; private set; }

    public override void SetAsEmpty(IImageLoaderTask task)
    {
        Current = null;
        Control?.ClearImage();
    }

    public override void Set(IImageLoaderTask task, SkiaCachedImage image, bool animated)
    {
        if (task.IsCancelled)
            return;
        var view = Control;
        if (view == null || ReferenceEquals(Current, image))
            return;

        Current = image;
        // The memory cache shares the bitmaps between views: the result releases nothing.
        var result = new LinuxImageSourceServiceResult(image.Bitmap, dispose: null)
        {
            Frames = image.Frames?.Select(f => new ImageFrame(f.Bitmap, f.Duration)).ToList(),
        };
        // An animated image plays as soon as it is shown, as FFImageLoading's platforms play GIFs.
        view.IsAnimationPlaying = image.Frames != null;
        view.ApplyResult(result, 1f);

        if (animated)
        {
            int duration = task.Parameters.FadeAnimationDuration ?? task.Configuration.FadeAnimationDuration;
            if (duration > 0)
            {
                // The resting opacity, not the view's current one, which a fade still running has lowered.
                float opacity = _opacity?.Invoke() ?? view.Opacity;
                view.Opacity = 0f;
                _ = view.FadeTo(opacity, (uint)duration, Easing.CubicInOut);
            }
        }

        if (task.Parameters.InvalidateLayoutEnabled ?? task.Configuration.InvalidateLayout)
            _layoutChanged?.Invoke();
    }
}

/// <summary>Loads FFImageLoading's <see cref="TaskParameter"/> into a <see cref="SkiaImage"/>, as its platforms' <c>Into</c> do.</summary>
public static class SkiaTaskParameterExtensions
{
    /// <summary>Starts the load into <paramref name="target"/>; null (and the view emptied) when there is no source.</summary>
    public static IScheduledWork? Into(this TaskParameter parameters, SkiaImageTarget target, SkiaImageService imageService)
    {
        if (parameters.SourceType != ImageSourceType.Stream && string.IsNullOrWhiteSpace(parameters.Path))
        {
            target.SetAsEmpty(null!);
            parameters.Dispose();
            return null;
        }
        var task = imageService.CreateTask(parameters, target);
        imageService.LoadImage(task);
        return task;
    }

    /// <summary>Starts the load into <paramref name="view"/>.</summary>
    public static IScheduledWork? Into(this TaskParameter parameters, SkiaImage view, SkiaImageService imageService)
        => parameters.Into(new SkiaImageTarget(view), imageService);
}
