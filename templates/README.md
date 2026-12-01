# OpenMaui Linux Project Templates

Project templates for .NET MAUI applications with OpenMaui: for Linux only, or for Android, iOS, Mac Catalyst, Windows and Linux in one project.

## Installation

```bash
dotnet new install OpenMaui.Linux.Templates
```

## Templates

Projects target .NET 11. For .NET 10, add `--Framework net10.0` to the `dotnet new` command.

### openmaui-app

Android, iOS, Mac Catalyst, Windows and Linux in one XAML project.

```bash
dotnet new openmaui-app -n MyApp
cd MyApp
dotnet run
```

Each OS builds its own platforms:

| OS | Builds |
|----|--------|
| Linux | Linux (no MAUI workload needed) |
| Windows | Android and Windows |
| macOS | iOS and Mac Catalyst |

`dotnet run` starts the Linux app on Linux. On Windows and macOS, install the MAUI workload and choose a target, for example `dotnet run -f net11.0-windows10.0.19041.0`.

### openmaui-linux

Basic Linux app with code-based UI.

```bash
dotnet new openmaui-linux -n MyApp
cd MyApp
dotnet run
```

### openmaui-linux-xaml

Full XAML support with standard MAUI syntax.

```bash
dotnet new openmaui-linux-xaml -n MyXamlApp
cd MyXamlApp
dotnet run
```

## Requirements

- .NET 11 SDK (`11.0.100` or later), or for .NET 10 projects the .NET 10 SDK or later
- Linux with X11 or Wayland
- SkiaSharp native dependencies (`libSkiaSharp.so`)

## Related Packages

- [OpenMaui.Controls.Linux](https://www.nuget.org/packages/OpenMaui.Controls.Linux) - Control library
- [OpenMaui.Hosting](https://www.nuget.org/packages/OpenMaui.Hosting) - Hosting integration

## License

MIT - See [LICENSE](https://github.com/open-maui/maui-linux/blob/main/LICENSE). `openmaui-app` is based on the .NET MAUI App template and includes the Open Sans fonts: see THIRD-PARTY-NOTICES.md.
