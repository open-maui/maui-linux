// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Linq;
using FluentAssertions;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Platform;
using Microsoft.Maui.Platform.Linux.Handlers;
using Xunit;

namespace Microsoft.Maui.Controls.Linux.Tests;

/// <summary>
/// IndicatorView.IndicatorTemplate: the template's views show the indicators instead of the drawn
/// ones, as on Windows, also when the template is set after the view is shown (MAUI 11.0.20).
/// </summary>
[Collection("LinuxApplication.Current")]
public class IndicatorTemplateTests
{
    private static readonly string[] Items = { "a", "b", "c" };

    private static DataTemplate Template() => new(() => new Label { Text = "o" });

    private static (HeadlessMauiHost Host, SkiaIndicatorView Platform) Show(IndicatorView indicator, bool withEngine = false)
    {
        var host = new HeadlessMauiHost(new ContentPage { Content = indicator }, withEngine, configure: builder =>
            builder.ConfigureMauiHandlers(handlers =>
                Microsoft.Maui.Hosting.MauiHandlersCollectionExtensions.AddHandler<IndicatorView, IndicatorViewHandler>(handlers)));
        return (host, (SkiaIndicatorView)indicator.Handler!.PlatformView!);
    }

    private static int TemplatedItems(SkiaIndicatorView platform) =>
        (platform.TemplateContent as SkiaLayoutView)?.Children.Count ?? 0;

    [Fact]
    public void Template_set_before_the_view_is_shown_shows_one_view_per_item()
    {
        var (host, platform) = Show(new IndicatorView { ItemsSource = Items, IndicatorTemplate = Template() });
        using (host)
        {
            platform.TemplateContent.Should().NotBeNull();
            TemplatedItems(platform).Should().Be(3);
            platform.Measure(new Microsoft.Maui.Graphics.Size(400, 100)).Width.Should().BeGreaterThan(0);
        }
    }

    [Fact]
    public void Template_set_after_the_view_is_shown_replaces_the_drawn_indicators()
    {
        var indicator = new IndicatorView { ItemsSource = Items };
        var (host, platform) = Show(indicator);
        using (host)
        {
            platform.TemplateContent.Should().BeNull();

            indicator.IndicatorTemplate = Template();

            platform.TemplateContent.Should().NotBeNull();
            TemplatedItems(platform).Should().Be(3);
        }
    }

    [Fact]
    public void Removing_the_template_brings_back_the_drawn_indicators()
    {
        var indicator = new IndicatorView { ItemsSource = Items, IndicatorTemplate = Template() };
        var (host, platform) = Show(indicator);
        using (host)
        {
            indicator.IndicatorTemplate = null;

            platform.TemplateContent.Should().BeNull();
            platform.Children.Should().BeEmpty();
            platform.Count.Should().Be(3);
        }
    }

    [Fact]
    public void Replacing_the_template_shows_the_new_one()
    {
        var indicator = new IndicatorView { ItemsSource = Items, IndicatorTemplate = Template() };
        var (host, platform) = Show(indicator);
        using (host)
        {
            var first = platform.TemplateContent;

            indicator.IndicatorTemplate = new DataTemplate(() => new Label { Text = "x" });

            platform.TemplateContent.Should().NotBeNull().And.NotBeSameAs(first);
            platform.Children.Should().ContainSingle();
            TemplatedItems(platform).Should().Be(3);
        }
    }

    [Fact]
    public void The_templated_indicators_are_drawn_in_the_indicator_colours()
    {
        var indicator = new IndicatorView
        {
            ItemsSource = Items,
            Position = 1,
            IndicatorColor = Colors.Blue,
            SelectedIndicatorColor = Colors.Red,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            IndicatorTemplate = new DataTemplate(() => new Label { WidthRequest = 20, HeightRequest = 20 }),
        };
        var (host, platform) = Show(indicator, withEngine: true);
        using (host)
        {
            host.Context.Render();
            var items = ((SkiaLayoutView)platform.TemplateContent!).Children;

            Center(host, items[0]).Should().Be((0, 0, 255));
            Center(host, items[1]).Should().Be((255, 0, 0), "the selected item takes SelectedIndicatorColor");
            Center(host, items[2]).Should().Be((0, 0, 255));
        }
    }

    private static (byte R, byte G, byte B) Center(HeadlessMauiHost host, SkiaView view)
    {
        var r = view.Bounds;
        var p = host.DisplayWindow.PixelAt((int)(r.X + r.Width / 2), (int)(r.Y + r.Height / 2));
        return (p.R, p.G, p.B);
    }
}
