// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using FluentAssertions;
using SkiaSharp;
using Xunit;

namespace Microsoft.Maui.Controls.Linux.Tests;

/// <summary>
/// A Label without a TextColor takes the theme's text colour, as WinUI's default foreground
/// does: light text on the dark theme's page, dark text on the light one. It kept the light
/// theme's dark text, so captions disappeared on a dark page.
/// </summary>
[Collection("LinuxApplication.Current")]
public class LabelThemeTextColorTests
{
    private static (int Light, int Dark) InkOf(AppTheme theme)
    {
        var label = new Label { Text = "WWWWWWWW", FontSize = 30, HorizontalOptions = LayoutOptions.Start, VerticalOptions = LayoutOptions.Start };
        using var host = new HeadlessMauiHost(new ContentPage { Content = label }, withEngine: true, width: 300, height: 100);
        host.Application.UserAppTheme = theme;
        host.Context.Render();

        int light = 0, dark = 0;
        for (int y = 0; y < 50; y++)
            for (int x = 0; x < 250; x++)
            {
                var p = host.DisplayWindow.PixelAt(x, y);
                var c = new SKColor(p.R, p.G, p.B);
                if (c.Red > 200 && c.Green > 200 && c.Blue > 200) light++;
                else if (c.Red < 40 && c.Green < 40 && c.Blue < 40) dark++; // text, below the dark page (#303030)
            }
        return (light, dark);
    }

    [Fact]
    public void Dark_theme_draws_light_text_on_a_dark_page()
    {
        var (light, dark) = InkOf(AppTheme.Dark);
        light.Should().BeGreaterThan(300, "the text is light");
        dark.Should().BeLessThan(50, "the page is the dark theme's #303030, not black text");
    }

    [Fact]
    public void Light_theme_draws_dark_text_on_a_light_page()
    {
        var (light, dark) = InkOf(AppTheme.Light);
        dark.Should().BeGreaterThan(300, "the text is dark");
        light.Should().BeGreaterThan(5000, "the page is white");
    }
}
