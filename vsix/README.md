# OpenMaui Visual Studio Extension

Adds the OpenMaui project templates to Visual Studio's New Project dialog:

- **OpenMaui Multi-Platform App** (`openmaui-app`): Android, iOS, Mac Catalyst, Windows and Linux
- **OpenMaui Linux XAML Application** (`openmaui-linux-xaml`): Linux only
- **OpenMaui Linux Application** (`openmaui-linux`): Linux only, with its UI in C#

All three ask for the framework: .NET 11 (the default) or .NET 10.

Install it from the [Visual Studio Marketplace](https://marketplace.visualstudio.com/items?itemName=MarketAlly.OpenMauiLinux), or in Visual Studio from Extensions > Manage Extensions (search for "OpenMaui").

They are the templates of `dotnet new`: the extension has no code and carries the `OpenMaui.Linux.Templates` package built from [`templates/`](../templates). `dotnet new install OpenMaui.Linux.Templates` adds the same templates to Visual Studio without the extension.

## Requirements

- For .NET 11: Visual Studio 2026, version 18.7 or later (the .NET 11 SDK needs MSBuild 18.7), and the .NET 11 SDK
- For .NET 10: Visual Studio 2026 and the .NET 10 SDK or later (Microsoft does not support .NET 10 or .NET 11 projects in Visual Studio 2022)
- For the multi-platform template: the **.NET Multi-platform App UI development** workload
- To run and debug a Linux-only project: [WSL](https://learn.microsoft.com/windows/wsl/about) with the project's .NET runtime (11 or 10) and OpenMaui's [system libraries](../docs/GETTING_STARTED.md#installing-dependencies) installed in the distribution, and Visual Studio's **.NET Debugging with WSL** component (Visual Studio Installer, Individual components)

## Running an app

A new Linux-only project (the multi-platform template has no WSL profile) has two launch profiles:

| Profile | Use |
|---------|-----|
| **WSL** | Visual Studio on Windows: runs the app in WSL and debugs it |
| **Linux** | On Linux: what `dotnet run` uses (it skips the WSL profile) |

The Linux app does not run on Windows itself. To publish a Linux-only project from Windows: `dotnet publish -c Release -r linux-x64` (or `linux-arm64`).

A multi-platform project builds each platform on its own OS: Android and Windows on Windows, iOS and Mac Catalyst on macOS, and Linux on Linux. Build and run its Linux app on Linux, with `dotnet run`.

## Building

On Windows, with the .NET 11 SDK (Visual Studio is not needed):

```bash
dotnet build vsix/OpenMaui.VisualStudio -c Release
```

The extension is `vsix/OpenMaui.VisualStudio/bin/Release/net472/OpenMaui.VisualStudio.vsix`. The last step, `VsixUtil.exe`, is a Windows program, so the build stops there on other systems. `-p:Version=` sets the version of the extension and of the templates in it. The release workflow builds it on a Windows runner (the `vsix` artifact).

## Files

| File | Purpose |
|------|---------|
| `OpenMaui.VisualStudio.csproj` | Packs the templates and adds them to the extension |
| `source.extension.vsixmanifest` | Name, version and supported Visual Studio versions |
| `Templates.pkgdef.in` | Tells Visual Studio's template engine where the templates are (the build fills in the version) |
