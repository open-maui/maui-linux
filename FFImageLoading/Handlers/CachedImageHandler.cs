// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using FFImageLoading;
using FFImageLoading.Maui;
using FFImageLoading.Maui.Args;
using FFImageLoading.Work;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform.Linux.FFImageLoading.Targets;
using Microsoft.Maui.Platform.Linux.Handlers;
using Microsoft.Maui.Platform.Linux.Services;
using SkiaSharp;

namespace Microsoft.Maui.Platform.Linux.FFImageLoading.Handlers;

/// <summary>
/// FFImageLoading's <see cref="CachedImage"/> on Linux, drawn by a <see cref="SkiaImage"/>.
/// It follows the Windows build's handler: the source (and its placeholders) loaded through
/// FFImageLoading with the view's settings, reloaded when Source changes, Aspect mapped, the
/// view's ReloadImage, Cancel and GetImageAsJpg/PngAsync answered, and IsLoading set while
/// a load runs.
/// </summary>
public sealed class CachedImageHandler : LinuxViewHandler<CachedImage, SkiaImage>
{
    public static IPropertyMapper<CachedImage, CachedImageHandler> Mapper =
        new PropertyMapper<CachedImage, CachedImageHandler>(ViewHandler.ViewMapper);

    private IScheduledWork? _currentTask;
    private LinuxImageSourceBinding? _lastSource;
    private SkiaImageTarget? _target;
    private bool _disconnected;

    public CachedImageHandler() : base(Mapper, ViewHandler.ViewCommandMapper)
    {
    }

    public CachedImageHandler(IPropertyMapper? mapper, CommandMapper? commandMapper = null)
        : base(mapper ?? Mapper, commandMapper ?? ViewHandler.ViewCommandMapper)
    {
    }

    private SkiaImageService? ImageService => MauiContext?.Services.GetService(typeof(IImageService)) as SkiaImageService;

    protected override SkiaImage CreatePlatformView() => new() { Aspect = Aspect.AspectFit };

    protected override void ConnectHandler(SkiaImage platformView)
    {
        base.ConnectHandler(platformView);
        _disconnected = false;
        _target = new SkiaImageTarget(platformView, InvalidateLayout, () => (float)(VirtualView?.Opacity ?? 1d));
        VirtualView.PropertyChanged += OnVirtualViewPropertyChanged;
        FFInternals.SetHooks(VirtualView, ReloadImage, CancelIfNeeded, GetImageAsJpgAsync, GetImageAsPngAsync);
        UpdateAspect();
        UpdateImage();
    }

    protected override void DisconnectHandler(SkiaImage platformView)
    {
        _disconnected = true;
        VirtualView.PropertyChanged -= OnVirtualViewPropertyChanged;
        CancelIfNeeded();
        FFInternals.SetHooks(VirtualView, null, null, null, null);
        _target = null;
        _lastSource = null;
        base.DisconnectHandler(platformView);
    }

    private void OnVirtualViewPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == CachedImage.SourceProperty.PropertyName)
            UpdateImage();
        else if (e.PropertyName == CachedImage.AspectProperty.PropertyName)
            UpdateAspect();
    }

    private void UpdateAspect()
    {
        if (PlatformView != null && VirtualView != null)
            PlatformView.Aspect = VirtualView.Aspect;
    }

    private void ReloadImage() => UpdateImage();

    private void CancelIfNeeded()
    {
        try
        {
            _currentTask?.Cancel();
        }
        catch (Exception)
        {
            // A task that already finished or was disposed.
        }
    }

    private void UpdateImage()
    {
        CancelIfNeeded();
        var image = VirtualView;
        var view = PlatformView;
        var target = _target;
        var service = ImageService;
        if (image == null || view == null || target == null || service == null || _disconnected)
            return;

        var source = LinuxImageSourceBinding.From(image.Source, image);
        if (source == null)
        {
            if (_lastSource == null)
                return;
            _lastSource = null;
            target.SetAsEmpty(null!);
            return;
        }

        if (!source.Equals(_lastSource))
        {
            // A different image: the old one does not stay up while the new one loads.
            _lastSource = null;
            target.SetAsEmpty(null!);
        }

        image.SetIsLoading(true);
        var loadingPlaceholder = LinuxImageSourceBinding.From(image.LoadingPlaceholder, image);
        var errorPlaceholder = LinuxImageSourceBinding.From(image.ErrorPlaceholder, image);
        var loader = FFInternals.Setup(image, source, loadingPlaceholder, errorPlaceholder);
        if (loader == null)
        {
            // CachedImage waits for its size (DownsampleToViewSize, an unsized vector) and
            // reloads itself once it has one.
            return;
        }

        float scale = view.DeviceScale;
        loader.Scale = scale > 0 ? scale : 1;

        var finish = loader.OnFinish;
        var success = loader.OnSuccess;
        loader.Finish(work =>
        {
            finish?.Invoke(work);
            if (!_disconnected)
                image.SetIsLoading(false);
        });
        loader.Success((information, result) =>
        {
            success?.Invoke(information, result);
            _lastSource = source;
        });

        if (!_disconnected)
            _currentTask = loader.Into(target, service);
    }

    // As the Windows handler: the view's parent measures again, so a size that depends on the image follows it.
    private void InvalidateLayout()
    {
        if (VirtualView is IView view)
            view.InvalidateMeasure();
        PlatformView?.InvalidateMeasure();
    }

    private Task<byte[]> GetImageAsJpgAsync(GetImageAsJpgArgs args) =>
        Task.FromResult(Encode(SKEncodedImageFormat.Jpeg, args.Quality, args.DesiredWidth, args.DesiredHeight));

    private Task<byte[]> GetImageAsPngAsync(GetImageAsPngArgs args) =>
        Task.FromResult(Encode(SKEncodedImageFormat.Png, 100, args.DesiredWidth, args.DesiredHeight));

    /// <summary>
    /// The shown image encoded, scaled (aspect kept) to fit the desired size when one is given;
    /// null when no image is shown, as on Windows.
    /// </summary>
    private byte[] Encode(SKEncodedImageFormat format, int quality, int desiredWidth, int desiredHeight)
    {
        var bitmap = _target?.Current?.Bitmap;
        if (bitmap == null)
            return null!;

        SKBitmap? scaled = null;
        try
        {
            if (desiredWidth != 0 || desiredHeight != 0)
            {
                double widthRatio = (double)desiredWidth / bitmap.Width;
                double heightRatio = (double)desiredHeight / bitmap.Height;
                double ratio = desiredWidth == 0 ? heightRatio : desiredHeight == 0 ? widthRatio : Math.Min(widthRatio, heightRatio);
                var info = new SKImageInfo(Math.Max(1, (int)(bitmap.Width * ratio)), Math.Max(1, (int)(bitmap.Height * ratio)), bitmap.ColorType, SKAlphaType.Premul);
                scaled = bitmap.Resize(info, new SKSamplingOptions(SKCubicResampler.Mitchell));
            }

            using var image = SKImage.FromBitmap(scaled ?? bitmap);
            using var data = image.Encode(format, quality);
            return data.ToArray();
        }
        finally
        {
            scaled?.Dispose();
        }
    }
}
