// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using FFImageLoading;
using FFImageLoading.Helpers;
using FFImageLoading.Maui;
using FFImageLoading.Work;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Maui.Hosting;
using Microsoft.Maui.Platform.Linux.FFImageLoading.DataResolvers;
using Microsoft.Maui.Platform.Linux.FFImageLoading.Handlers;
using Microsoft.Maui.Platform.Linux.FFImageLoading.Helpers;

namespace Microsoft.Maui.Platform.Linux.FFImageLoading.Hosting;

/// <summary>
/// Opt-in registration for FFImageLoading.Maui on Linux. Call it after
/// <c>UseFFImageLoading()</c> and <c>UseLinux()</c>:
///
/// <code>
/// builder
///     .UseMauiApp&lt;App&gt;()
///     .UseFFImageLoading()          // FFImageLoading's own registration
///     .UseLinux()
///     .UseLinuxFFImageLoading();    // this: CachedImage on Linux
/// </code>
///
/// FFImageLoading's platform-neutral build, which a Linux app loads, registers its caches and
/// scheduler but no image service, decoder or CachedImage handler, so <c>new CachedImage()</c>
/// throws. This registers <see cref="SkiaImageService"/>, the main-thread dispatcher, the
/// data resolvers and <see cref="CachedImageHandler"/>. Safe to call on Windows, Android, iOS
/// and Mac Catalyst: it does nothing there, so the same MauiProgram.cs works everywhere.
/// </summary>
public static class LinuxFFImageLoadingBuilderExtensions
{
    public static MauiAppBuilder UseLinuxFFImageLoading(this MauiAppBuilder builder)
    {
        if (!OperatingSystem.IsLinux())
            return builder;

        FFInternals.Verify();

        var services = builder.Services;
        // FFImageLoading's shared services (configuration, caches, scheduler), when the app
        // has not called UseFFImageLoading() first.
        if (!services.Any(d => d.ServiceType == typeof(global::FFImageLoading.Config.IConfiguration)))
            global::FFImageLoading.HostingExtensions.RegisterServices(services);

        services.Replace(ServiceDescriptor.Singleton<IMainThreadDispatcher, LinuxMainThreadDispatcher>());
        services.Replace(ServiceDescriptor.Singleton<IPlatformPerformance, EmptyPlatformPerformance>());
        services.Replace(ServiceDescriptor.Singleton<IDataResolverFactory, LinuxDataResolverFactory>());
        services.Replace(ServiceDescriptor.Singleton<IImageService, SkiaImageService>());

        builder.ConfigureMauiHandlers(handlers => handlers.AddHandler<CachedImage, CachedImageHandler>());
        return builder;
    }
}
