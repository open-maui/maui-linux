// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using FFImageLoading.Helpers;
using Microsoft.Maui.Dispatching;

namespace Microsoft.Maui.Platform.Linux.FFImageLoading.Helpers;

/// <summary>
/// Runs FFImageLoading's UI work (setting an image on its view, its Success, Error and
/// Finish events) on the app's main thread, through MAUI's dispatcher; inline when the
/// caller is already on it.
/// </summary>
public sealed class LinuxMainThreadDispatcher : IMainThreadDispatcher
{
    private static IDispatcher? Dispatcher =>
        Microsoft.Maui.Controls.Application.Current?.Dispatcher ?? Microsoft.Maui.Dispatching.Dispatcher.GetForCurrentThread();

    public Task PostAsync(Action action)
    {
        if (action == null)
            return Task.CompletedTask;
        var dispatcher = Dispatcher;
        if (dispatcher == null || !dispatcher.IsDispatchRequired)
        {
            action();
            return Task.CompletedTask;
        }
        return dispatcher.DispatchAsync(action);
    }

    public Task PostAsync(Func<Task> action)
    {
        if (action == null)
            return Task.CompletedTask;
        var dispatcher = Dispatcher;
        if (dispatcher == null || !dispatcher.IsDispatchRequired)
            return action();
        return dispatcher.DispatchAsync(action);
    }
}
