// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using FluentAssertions;
using Microsoft.Maui.Platform;
using Xunit;

namespace Microsoft.Maui.Controls.Linux.Tests.Handlers;

/// <summary>
/// A Picker's drop-down in a scrolled page: the item under the pointer is the one chosen and
/// highlighted. The drop-down is drawn in window coordinates and the press arrived in the
/// scrolled content's space, so the page's scroll offset moved the choice down the list
/// (GitCleaner's Settings page, scrolled to its language and editor pickers).
/// </summary>
[Collection("LinuxApplication.Current")]
public class ScrolledPickerDropdownTests
{
    private static readonly string[] Items = { "zero", "one", "two", "three", "four" };

    private static (HeadlessMauiHost Host, Picker Picker, SkiaPicker Platform) Show(double scrollY)
    {
        var picker = new Picker { ItemsSource = Items, HeightRequest = 40 };
        var stack = new VerticalStackLayout { Children = { new BoxView { HeightRequest = 500 }, picker, new BoxView { HeightRequest = 1200 } } };
        var scroll = new ScrollView { Content = stack };
        var host = new HeadlessMauiHost(new ContentPage { Content = scroll }, withEngine: true);
        host.Context.Render();
        scroll.ScrollToAsync(0, scrollY, false).GetAwaiter().GetResult();
        host.Context.Render();
        return (host, picker, (SkiaPicker)picker.Handler!.PlatformView!);
    }

    private static void Click(HeadlessMauiHost host, float x, float y)
    {
        host.DisplayWindow.RaisePointerMoved(x, y);
        host.DisplayWindow.RaisePointerPressed(x, y, PointerButton.Left);
        host.DisplayWindow.RaisePointerReleased(x, y);
        host.Context.Render();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(300)]
    [InlineData(420)]
    public void The_item_clicked_in_the_drop_down_is_selected(double scrollY)
    {
        var (host, picker, platform) = Show(scrollY);
        using (host)
        {
            var screen = platform.ScreenBounds;
            float x = (float)(screen.X + screen.Width / 2);
            Click(host, x, (float)(screen.Y + screen.Height / 2));
            platform.IsOpen.Should().BeTrue();

            // The list opens 4 pixels below the picker, one ItemHeight per item, or above it
            // when it would run past the window's bottom (600).
            double listHeight = Items.Length * platform.ItemHeight;
            double listTop = screen.Bottom + 4 + listHeight > 600 ? screen.Top - 4 - listHeight : screen.Bottom + 4;
            float itemY = (float)(listTop + platform.ItemHeight * 2.5);
            Click(host, x, itemY);

            picker.SelectedIndex.Should().Be(2);
            platform.IsOpen.Should().BeFalse();
        }
    }
}
