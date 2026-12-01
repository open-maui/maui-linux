# OpenMaui Linux Project Templates

Project templates for building .NET MAUI applications on Linux desktop using OpenMaui.

## Installation

```bash
dotnet new install OpenMaui.Linux.Templates
```

## Templates

Projects target .NET 11. For .NET 10, add `--Framework net10.0` to the `dotnet new` command.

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

MIT - See [LICENSE](https://github.com/open-maui/maui-linux/blob/main/LICENSE)
