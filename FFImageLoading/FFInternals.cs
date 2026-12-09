// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Reflection;
using FFImageLoading;
using FFImageLoading.Maui;
using FFImageLoading.Maui.Args;
using FFImageLoading.Work;

namespace Microsoft.Maui.Platform.Linux.FFImageLoading;

/// <summary>
/// The internal members of FFImageLoading.Maui the bridge needs, bound once by name. A
/// platform's own handler and decoders sit inside FFImageLoading's assembly and use them
/// directly: <c>ImageInformation</c>'s size and path setters, <c>CachedImage</c>'s handler
/// hooks (reload, cancel, image as PNG/JPG) and its <c>SetupOnBeforeImageLoading</c>, which
/// turns the view's properties into the load's parameters. Bound against FFImageLoading.Maui
/// 1.3.2; <see cref="Verify"/> names any member a later release renamed.
/// </summary>
internal static class FFInternals
{
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static readonly MethodInfo? s_setCurrentSize = typeof(ImageInformation).GetMethod("SetCurrentSize", Instance);
    private static readonly MethodInfo? s_setOriginalSize = typeof(ImageInformation).GetMethod("SetOriginalSize", Instance);
    private static readonly MethodInfo? s_setFilePath = typeof(ImageInformation).GetMethod("SetFilePath", Instance);
    private static readonly MethodInfo? s_setPath = typeof(ImageInformation).GetMethod("SetPath", Instance);

    private static readonly FieldInfo? s_reloadImage = typeof(CachedImage).GetField("InternalReloadImage", Instance);
    private static readonly FieldInfo? s_cancel = typeof(CachedImage).GetField("InternalCancel", Instance);
    private static readonly FieldInfo? s_getImageAsJpg = typeof(CachedImage).GetField("InternalGetImageAsJPG", Instance);
    private static readonly FieldInfo? s_getImageAsPng = typeof(CachedImage).GetField("InternalGetImageAsPNG", Instance);

    private static readonly MethodInfo? s_setupOnBeforeImageLoading = typeof(CachedImage).GetMethod(
        "SetupOnBeforeImageLoading", Instance, null,
        new[] { typeof(TaskParameter).MakeByRefType(), typeof(IImageSourceBinding), typeof(IImageSourceBinding), typeof(IImageSourceBinding) },
        null);

    /// <summary>The members that are missing, by name; empty when every binding resolved.</summary>
    public static IReadOnlyList<string> Missing()
    {
        var missing = new List<string>();
        void Check(object? member, string name) { if (member == null) missing.Add(name); }
        Check(s_setCurrentSize, "ImageInformation.SetCurrentSize");
        Check(s_setOriginalSize, "ImageInformation.SetOriginalSize");
        Check(s_setFilePath, "ImageInformation.SetFilePath");
        Check(s_setPath, "ImageInformation.SetPath");
        Check(s_reloadImage, "CachedImage.InternalReloadImage");
        Check(s_cancel, "CachedImage.InternalCancel");
        Check(s_getImageAsJpg, "CachedImage.InternalGetImageAsJPG");
        Check(s_getImageAsPng, "CachedImage.InternalGetImageAsPNG");
        Check(s_setupOnBeforeImageLoading, "CachedImage.SetupOnBeforeImageLoading(out TaskParameter, ...)");
        return missing;
    }

    /// <summary>Throws, naming them, when members the bridge needs are missing.</summary>
    public static void Verify()
    {
        var missing = Missing();
        if (missing.Count > 0)
            throw new InvalidOperationException(
                "OpenMaui.Controls.Linux.FFImageLoading does not support this FFImageLoading.Maui release (built against 1.3.2); missing: "
                + string.Join(", ", missing));
    }

    public static void SetCurrentSize(ImageInformation info, int width, int height) => s_setCurrentSize?.Invoke(info, new object[] { width, height });

    public static void SetOriginalSize(ImageInformation info, int width, int height) => s_setOriginalSize?.Invoke(info, new object[] { width, height });

    public static void SetFilePath(ImageInformation info, string path) => s_setFilePath?.Invoke(info, new object[] { path });

    public static void SetPath(ImageInformation info, string path) => s_setPath?.Invoke(info, new object[] { path });

    /// <summary>Connects (or, with nulls, disconnects) a handler's reload, cancel and image-export hooks.</summary>
    public static void SetHooks(CachedImage image, Action? reload, Action? cancel,
        Func<GetImageAsJpgArgs, Task<byte[]>>? asJpg, Func<GetImageAsPngArgs, Task<byte[]>>? asPng)
    {
        s_reloadImage?.SetValue(image, reload);
        s_cancel?.SetValue(image, cancel);
        s_getImageAsJpg?.SetValue(image, asJpg);
        s_getImageAsPng?.SetValue(image, asPng);
    }

    /// <summary>
    /// CachedImage's own <c>SetupOnBeforeImageLoading</c>: the load for <paramref name="source"/>
    /// with the view's settings (placeholders, downsampling, transformations, cache, retry,
    /// events). Null when it waits for a size (it reloads itself once it has one) or the source
    /// has no supported type. A subclass's override runs, as on the other platforms.
    /// </summary>
    public static TaskParameter? Setup(CachedImage image, IImageSourceBinding source, IImageSourceBinding? loadingPlaceholder, IImageSourceBinding? errorPlaceholder)
    {
        if (s_setupOnBeforeImageLoading == null)
            return null;
        var args = new object?[] { null, source, loadingPlaceholder, errorPlaceholder };
        try
        {
            s_setupOnBeforeImageLoading.Invoke(image, args);
        }
        catch (TargetInvocationException ex) when (ex.InnerException != null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
        }
        return args[0] as TaskParameter;
    }
}
