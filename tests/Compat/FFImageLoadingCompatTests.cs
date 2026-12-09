// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Reflection;
using FFImageLoading.Maui;
using FFImageLoading.Transformations;
using FFImageLoading.Work;
using FluentAssertions;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Platform;
using Microsoft.Maui.Platform.Linux.FFImageLoading.Hosting;
using SkiaSharp;
using Xunit;

namespace OpenMaui.Compat.Tests;

/// <summary>
/// FFImageLoading.Maui 1.3.2 (ships net8.0/net9.0 assets; its net9.0 build is the one a
/// net11.0 app loads). That platform-neutral build has no image service, decoder or
/// CachedImage handler, so <c>new CachedImage()</c> throws; OpenMaui.Controls.Linux.FFImageLoading
/// (<c>UseLinuxFFImageLoading()</c>) supplies them on Skia. These run CachedImage through the
/// library's own registration (<c>UseFFImageLoading()</c>) plus the bridge.
/// </summary>
[Collection(CompatHost.Collection)]
public class FFImageLoadingCompatTests
{
    // Three 8x8 frames: red (50 ms), blue (60 ms), green (70 ms).
    private const string AnimatedGif =
        "R0lGODlhCAAIAIEAAP8AAAAAAAAAAAAAACH/C05FVFNDQVBFMi4wAwEAAAAh+QQABQAAACwAAAAACAAIAAAIDwABCBxIsKDBgwgTKkwYEAAh+QQBBgABACwAAAAACAAIAIEAAP8AAAAAAAAAAAAIDwABCBxIsKDBgwgTKkwYEAAh+QQBBwABACwAAAAACAAIAIEA/wAAAAAAAAAAAAAIDwABCBxIsKDBgwgTKkwYEAA7";

    // 20x10, red left half and blue right half, EXIF orientation 6 (shown rotated 90 degrees
    // clockwise): upright it is 10x20 with red on top.
    private const string RotatedJpeg =
        "/9j/4AAQSkZJRgABAQAAAQABAAD/4QAiRXhpZgAATU0AKgAAAAgAAQESAAMAAAABAAYAAAAAAAD/2wBDAAIBAQEBAQIBAQECAgICAgQDAgICAgUEBAMEBgUGBgYFBgYGBwkIBgcJBwYGCAsICQoKCgoKBggLDAsKDAkKCgr/2wBDAQICAgICAgUDAwUKBwYHCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgoKCgr/wAARCAAKABQDASIAAhEBAxEB/8QAHwAAAQUBAQEBAQEAAAAAAAAAAAECAwQFBgcICQoL/8QAtRAAAgEDAwIEAwUFBAQAAAF9AQIDAAQRBRIhMUEGE1FhByJxFDKBkaEII0KxwRVS0fAkM2JyggkKFhcYGRolJicoKSo0NTY3ODk6Q0RFRkdISUpTVFVWV1hZWmNkZWZnaGlqc3R1dnd4eXqDhIWGh4iJipKTlJWWl5iZmqKjpKWmp6ipqrKztLW2t7i5usLDxMXGx8jJytLT1NXW19jZ2uHi4+Tl5ufo6erx8vP09fb3+Pn6/8QAHwEAAwEBAQEBAQEBAQAAAAAAAAECAwQFBgcICQoL/8QAtREAAgECBAQDBAcFBAQAAQJ3AAECAxEEBSExBhJBUQdhcRMiMoEIFEKRobHBCSMzUvAVYnLRChYkNOEl8RcYGRomJygpKjU2Nzg5OkNERUZHSElKU1RVVldYWVpjZGVmZ2hpanN0dXZ3eHl6goOEhYaHiImKkpOUlZaXmJmaoqOkpaanqKmqsrO0tba3uLm6wsPExcbHyMnK0tPU1dbX2Nna4uPk5ebn6Onq8vP09fb3+Pn6/9oADAMBAAIRAxEAPwD4vr5y+PP/ACVfVf8Ath/6Ijr6Nr5y+PP/ACVfVf8Ath/6Ijr9T/Zxf8nvzH/sXVv/AFJwh/o99Pj/AJM9gf8AsPpf+o+KOQooor/ak/yNP//Z";

    private static string WritePng(SKColor color, int width = 20, int height = 20)
    {
        var path = Path.Combine(Path.GetTempPath(), $"openmaui-compat-{Guid.NewGuid():N}.png");
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(color);
        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        File.WriteAllBytes(path, data.ToArray());
        return path;
    }

    /// <summary>
    /// FFImageLoading's ServiceHelper keeps the first app's service provider in a static
    /// field; each test host is a new app, so it is cleared before a CachedImage is created.
    /// </summary>
    private static void ResetServiceHelper() =>
        typeof(FFImageLoading.Helpers.ServiceHelper).GetField("_serviceProvider", BindingFlags.Static | BindingFlags.NonPublic)!.SetValue(null, null);

    private static CompatHost Host(bool withBridge = true)
    {
        var host = new CompatHost(new ContentPage { BackgroundColor = Colors.White }, b =>
        {
            b.UseFFImageLoading();
            if (withBridge)
                b.UseLinuxFFImageLoading();
        });
        ResetServiceHelper();
        return host;
    }

    private static CachedImage Show(CompatHost host, CachedImage image)
    {
        // The fade-in is an animation, and this host does not tick animations.
        image.FadeAnimationEnabled = false;
        image.HorizontalOptions = LayoutOptions.Start;
        image.VerticalOptions = LayoutOptions.Start;
        ((ContentPage)host.Page).Content = image;
        host.Render();
        return image;
    }

    /// <summary>Renders until <paramref name="done"/> holds (the load runs on FFImageLoading's scheduler).</summary>
    private static void RenderUntil(CompatHost host, Func<bool> done, string what)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (!done())
        {
            if (DateTime.UtcNow > deadline)
                throw new TimeoutException($"Timed out waiting for {what}");
            Thread.Sleep(15);
            host.Render();
        }
        host.Render();
    }

    private static SKColor Pixel(CompatHost host, int x, int y)
    {
        var p = host.DisplayWindow.PixelAt(x, y);
        return new SKColor(p.R, p.G, p.B, p.A);
    }

    private static void ShouldBeNear(SKColor actual, SKColor expected, int tolerance = 40)
    {
        Math.Abs(actual.Red - expected.Red).Should().BeLessThanOrEqualTo(tolerance, $"red of {actual} vs {expected}");
        Math.Abs(actual.Green - expected.Green).Should().BeLessThanOrEqualTo(tolerance, $"green of {actual} vs {expected}");
        Math.Abs(actual.Blue - expected.Blue).Should().BeLessThanOrEqualTo(tolerance, $"blue of {actual} vs {expected}");
    }

    private sealed class Events
    {
        public ImageInformation? Information;
        public LoadingResult? Result;
        public Exception? Error;
        public int Finished;

        public static Events Of(CachedImage image)
        {
            var events = new Events();
            image.Success += (_, e) => { events.Information = e.ImageInformation; events.Result = e.LoadingResult; };
            image.Error += (_, e) => events.Error = e.Exception;
            image.Finish += (_, _) => Interlocked.Increment(ref events.Finished);
            return events;
        }
    }

    /// <summary>
    /// The reason the bridge exists: without it, FFImageLoading's platform-neutral build has no
    /// image service. When this starts failing, FFImageLoading gained one of its own.
    /// </summary>
    [Fact]
    public void Without_the_bridge_CachedImage_cannot_be_constructed()
    {
        using var host = Host(withBridge: false);

        var construct = () => new CachedImage();

        construct.Should().Throw<InvalidOperationException>().WithMessage("*FFImageLoading.IImageService*");
    }

    [Fact]
    public void CachedImage_renders_a_file()
    {
        var png = WritePng(SKColors.Red);
        try
        {
            using var host = Host();
            var image = new CachedImage { Source = ImageSource.FromFile(png), WidthRequest = 20, HeightRequest = 20 };
            var events = Events.Of(image);
            Show(host, image);

            RenderUntil(host, () => events.Finished > 0, "the load");
            events.Error.Should().BeNull();
            events.Result.Should().Be(LoadingResult.Disk);
            image.IsLoading.Should().BeFalse();
            host.CountPixelsNear(SKColors.Red, new SKRectI(0, 0, 20, 20)).Should().BeGreaterThan(300);
        }
        finally
        {
            File.Delete(png);
        }
    }

    [Fact]
    public void A_second_view_of_the_same_image_comes_from_the_memory_cache()
    {
        var png = WritePng(SKColors.Blue);
        try
        {
            using var host = Host();
            var first = new CachedImage { Source = ImageSource.FromFile(png), WidthRequest = 20, HeightRequest = 20 };
            var firstEvents = Events.Of(first);
            Show(host, first);
            RenderUntil(host, () => firstEvents.Finished > 0, "the first load");

            var second = new CachedImage { Source = ImageSource.FromFile(png), WidthRequest = 20, HeightRequest = 20 };
            var secondEvents = Events.Of(second);
            Show(host, second);
            RenderUntil(host, () => secondEvents.Finished > 0, "the second load");

            secondEvents.Result.Should().Be(LoadingResult.MemoryCache);
            host.CountPixelsNear(SKColors.Blue, new SKRectI(0, 0, 20, 20)).Should().BeGreaterThan(300);
        }
        finally
        {
            File.Delete(png);
        }
    }

    [Fact]
    public void A_stream_and_a_data_url_load()
    {
        using var red = new SKBitmap(10, 10);
        red.Erase(SKColors.Lime);
        using var encoded = red.Encode(SKEncodedImageFormat.Png, 100);
        var bytes = encoded.ToArray();

        using var host = Host();
        var fromStream = new CachedImage { Source = ImageSource.FromStream(() => new MemoryStream(bytes)), WidthRequest = 10, HeightRequest = 10 };
        var streamEvents = Events.Of(fromStream);
        Show(host, fromStream);
        RenderUntil(host, () => streamEvents.Finished > 0, "the stream load");
        streamEvents.Error.Should().BeNull();
        host.CountPixelsNear(SKColors.Lime, new SKRectI(0, 0, 10, 10)).Should().BeGreaterThan(80);

        var fromDataUrl = new CachedImage
        {
            Source = new DataUrlImageSource("data:image/png;base64," + Convert.ToBase64String(bytes)),
            WidthRequest = 10,
            HeightRequest = 10,
        };
        var dataEvents = Events.Of(fromDataUrl);
        Show(host, fromDataUrl);
        RenderUntil(host, () => dataEvents.Finished > 0, "the data URL load");
        dataEvents.Error.Should().BeNull();
        host.CountPixelsNear(SKColors.Lime, new SKRectI(0, 0, 10, 10)).Should().BeGreaterThan(80);
    }

    [Fact]
    public void CircleTransformation_clears_the_corners()
    {
        var png = WritePng(SKColors.Red, 40, 40);
        try
        {
            using var host = Host();
            var image = new CachedImage
            {
                Source = ImageSource.FromFile(png),
                WidthRequest = 40,
                HeightRequest = 40,
                Transformations = { new CircleTransformation() },
            };
            var events = Events.Of(image);
            Show(host, image);
            RenderUntil(host, () => events.Finished > 0, "the load");

            events.Error.Should().BeNull();
            ShouldBeNear(Pixel(host, 20, 20), SKColors.Red);
            ShouldBeNear(Pixel(host, 2, 2), SKColors.White);
            ShouldBeNear(Pixel(host, 37, 37), SKColors.White);
        }
        finally
        {
            File.Delete(png);
        }
    }

    [Fact]
    public void GrayscaleTransformation_removes_the_colour()
    {
        var png = WritePng(SKColors.Red);
        try
        {
            using var host = Host();
            var image = new CachedImage
            {
                Source = ImageSource.FromFile(png),
                WidthRequest = 20,
                HeightRequest = 20,
                Transformations = { new GrayscaleTransformation() },
            };
            var events = Events.Of(image);
            Show(host, image);
            RenderUntil(host, () => events.Finished > 0, "the load");

            // FFImageLoading's grayscale matrix: red 255 becomes 0.33 * 255 on each channel.
            ShouldBeNear(Pixel(host, 10, 10), new SKColor(84, 84, 84), tolerance: 4);
        }
        finally
        {
            File.Delete(png);
        }
    }

    [Fact]
    public void Downsampling_decodes_at_the_requested_size()
    {
        var png = WritePng(SKColors.Red, 40, 40);
        try
        {
            using var host = Host();
            var image = new CachedImage
            {
                Source = ImageSource.FromFile(png),
                WidthRequest = 40,
                HeightRequest = 40,
                DownsampleWidth = 10,
                DownsampleUseDipUnits = false,
            };
            var events = Events.Of(image);
            Show(host, image);
            RenderUntil(host, () => events.Finished > 0, "the load");

            events.Information!.OriginalWidth.Should().Be(40);
            events.Information.CurrentWidth.Should().Be(10);
            events.Information.CurrentHeight.Should().Be(10);
        }
        finally
        {
            File.Delete(png);
        }
    }

    [Fact]
    public void An_animated_gif_keeps_its_frames()
    {
        var bytes = Convert.FromBase64String(AnimatedGif);
        using var host = Host();
        var image = new CachedImage { Source = ImageSource.FromStream(() => new MemoryStream(bytes)), WidthRequest = 8, HeightRequest = 8 };
        var events = Events.Of(image);
        Show(host, image);
        RenderUntil(host, () => events.Finished > 0, "the load");

        events.Information!.Type.Should().Be(ImageInformation.ImageType.GIF);
        var frames = typeof(SkiaImage).GetField("_animationFrames", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(CompatHost.PlatformOf(image)) as System.Collections.ICollection;
        frames.Should().NotBeNull();
        frames!.Count.Should().Be(3);
        ShouldBeNear(Pixel(host, 4, 4), SKColors.Red);
    }

    [Fact]
    public void A_jpeg_is_turned_upright_by_its_exif_orientation()
    {
        var bytes = Convert.FromBase64String(RotatedJpeg);
        using var host = Host();
        var image = new CachedImage { Source = ImageSource.FromStream(() => new MemoryStream(bytes)), WidthRequest = 10, HeightRequest = 20 };
        var events = Events.Of(image);
        Show(host, image);
        RenderUntil(host, () => events.Finished > 0, "the load");

        events.Information!.CurrentWidth.Should().Be(10);
        events.Information.CurrentHeight.Should().Be(20);
        ShouldBeNear(Pixel(host, 5, 4), SKColors.Red);
        ShouldBeNear(Pixel(host, 5, 15), SKColors.Blue);
    }

    [Fact]
    public void A_missing_file_shows_the_error_placeholder()
    {
        var placeholder = WritePng(SKColors.Green);
        try
        {
            using var host = Host();
            var image = new CachedImage
            {
                Source = ImageSource.FromFile("/nonexistent/openmaui-missing.png"),
                ErrorPlaceholder = ImageSource.FromFile(placeholder),
                WidthRequest = 20,
                HeightRequest = 20,
            };
            var events = Events.Of(image);
            Show(host, image);
            RenderUntil(host, () => events.Finished > 0, "the load");

            events.Error.Should().NotBeNull();
            RenderUntil(host, () => host.CountPixelsNear(SKColors.Green, new SKRectI(0, 0, 20, 20)) > 300, "the error placeholder");
        }
        finally
        {
            File.Delete(placeholder);
        }
    }

    [Fact]
    public async Task GetImageAsPngAsync_encodes_the_shown_image()
    {
        var png = WritePng(SKColors.Red, 40, 20);
        try
        {
            using var host = Host();
            var image = new CachedImage { Source = ImageSource.FromFile(png), WidthRequest = 40, HeightRequest = 20 };
            var events = Events.Of(image);
            Show(host, image);
            RenderUntil(host, () => events.Finished > 0, "the load");

            var bytes = await image.GetImageAsPngAsync(desiredWidth: 10);

            using var decoded = SKBitmap.Decode(bytes);
            decoded.Width.Should().Be(10);
            decoded.Height.Should().Be(5);
            ShouldBeNear(decoded.GetPixel(5, 2), SKColors.Red, tolerance: 4);
        }
        finally
        {
            File.Delete(png);
        }
    }

    [Fact]
    public void A_new_source_replaces_the_image()
    {
        var red = WritePng(SKColors.Red);
        var blue = WritePng(SKColors.Blue);
        try
        {
            using var host = Host();
            var image = new CachedImage { Source = ImageSource.FromFile(red), WidthRequest = 20, HeightRequest = 20 };
            var events = Events.Of(image);
            Show(host, image);
            RenderUntil(host, () => events.Finished > 0, "the first load");

            image.Source = ImageSource.FromFile(blue);
            RenderUntil(host, () => events.Finished > 1, "the second load");

            host.CountPixelsNear(SKColors.Blue, new SKRectI(0, 0, 20, 20)).Should().BeGreaterThan(300);
        }
        finally
        {
            File.Delete(red);
            File.Delete(blue);
        }
    }
}
