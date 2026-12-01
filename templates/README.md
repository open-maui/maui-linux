# OpenMaui Linux Project Templates

Project templates for building .NET MAUI applications on Linux desktop using OpenMaui.

## Installation

For .NET 10 (without a version, the newest templates are for .NET 11):

```bash
dotnet new install "OpenMaui.Linux.Templates@10.0.*"
```

## Templates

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

- .NET 10.0 SDK or later
- Linux with X11 or Wayland
- SkiaSharp native dependencies (`libSkiaSharp.so`)

## Related Packages

- [OpenMaui.Controls.Linux](https://www.nuget.org/packages/OpenMaui.Controls.Linux) - Control library
- [OpenMaui.Hosting](https://www.nuget.org/packages/OpenMaui.Hosting) - Hosting integration

## License

MIT - See [LICENSE](https://github.com/open-maui/maui-linux/blob/main/LICENSE)
