// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;
using FluentAssertions;
using Microsoft.Maui.Platform.Linux.MediaElement.Native;
using Microsoft.Maui.Platform.Linux.MediaElement.Views;
using Xunit;

namespace Microsoft.Maui.Platform.Tests.MediaElement;

/// <summary>
/// MediaElement's Volume and ShouldMute on playbin (issue #31): the values reach the real
/// playbin's properties unchanged, and every playbin the element builds gets them. The source
/// does not exist, so nothing plays. Returns early where GStreamer is missing.
/// The variadic g_object_set that #31 replaced fails only where the P/Invoke leaves AL at 0,
/// so a machine where it does not would pass the value tests with it too.
/// </summary>
public class PlaybinVolumeTests
{
    private const string FirstSource = "file:///nonexistent/openmaui-volume-1.wav";
    private const string SecondSource = "file:///nonexistent/openmaui-volume-2.wav";

    [DllImport("libgobject-2.0.so.0", EntryPoint = "g_object_get")]
    private static extern void g_object_get_int(IntPtr obj, [MarshalAs(UnmanagedType.LPUTF8Str)] string property, out int value, IntPtr terminator);

    private static bool HasPlaybin()
    {
        try
        {
            GStreamerInterop.EnsureInitialized();
        }
        catch (InvalidOperationException)
        {
            return false;
        }
        var playbin = GStreamerInterop.gst_element_factory_make("playbin", null);
        if (playbin == IntPtr.Zero) return false;
        GStreamerInterop.gst_object_unref(playbin);
        return true;
    }

    private static double Volume(SkiaMediaElement element)
    {
        element.Playbin.Should().NotBe(IntPtr.Zero, "the source built a playbin");
        return GStreamerInterop.GetDoubleProperty(element.Playbin, "volume");
    }

    private static bool Muted(SkiaMediaElement element)
    {
        element.Playbin.Should().NotBe(IntPtr.Zero, "the source built a playbin");
        g_object_get_int(element.Playbin, "mute", out int mute, IntPtr.Zero);
        return mute != 0;
    }

    [Theory]
    [InlineData(0.0, 0.0)]
    [InlineData(0.3, 0.3)]
    [InlineData(0.6, 0.6)]
    [InlineData(1.0, 1.0)]
    [InlineData(1.5, 1.0)]
    public void A_volume_set_while_a_source_is_loaded_reaches_playbin(double volume, double expected)
    {
        if (!HasPlaybin()) return;
        using var element = new SkiaMediaElement();
        element.SetSource(FirstSource);

        element.SetVolume(0.5);
        element.SetVolume(volume);

        Volume(element).Should().BeApproximately(expected, 1e-9);
    }

    [Fact]
    public void Volume_and_mute_set_before_the_source_reach_its_playbin()
    {
        if (!HasPlaybin()) return;
        using var element = new SkiaMediaElement();
        element.SetVolume(0.3);
        element.SetMute(true);

        element.SetSource(FirstSource);

        Volume(element).Should().BeApproximately(0.3, 1e-9);
        Muted(element).Should().BeTrue();
    }

    [Fact]
    public void Volume_and_mute_carry_over_to_the_next_source_and_to_a_rebuild()
    {
        if (!HasPlaybin()) return;
        using var element = new SkiaMediaElement();
        element.SetSource(FirstSource);
        element.SetVolume(0.6);
        element.SetMute(true);

        element.SetSource(SecondSource);
        Volume(element).Should().BeApproximately(0.6, 1e-9);
        Muted(element).Should().BeTrue();

        element.RebuildPipelineForPixelCopy();
        Volume(element).Should().BeApproximately(0.6, 1e-9);
        Muted(element).Should().BeTrue();
    }

    [Fact]
    public void A_source_starts_at_full_volume_and_unmuted_by_default()
    {
        if (!HasPlaybin()) return;
        using var element = new SkiaMediaElement();
        element.SetSource(FirstSource);

        Volume(element).Should().Be(1.0);
        Muted(element).Should().BeFalse();
    }
}
