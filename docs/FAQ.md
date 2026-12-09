# Frequently Asked Questions

## Visual Studio Integration

### How do I create an OpenMaui app in Visual Studio?

Install the [OpenMaui extension](https://marketplace.visualstudio.com/items?itemName=MarketAlly.OpenMauiLinux) from the Visual Studio Marketplace (in Visual Studio: Extensions > Manage Extensions, search for "OpenMaui"). Or install the `dotnet new` templates, which Visual Studio also lists in its New Project dialog:

```bash
dotnet new install OpenMaui.Linux.Templates
```

Use one or the other: the extension carries the same templates, so if you installed them with `dotnet new install`, run `dotnet new uninstall OpenMaui.Linux.Templates` before installing the extension.

Restart Visual Studio, then search for "OpenMaui" in File > New > Project. **OpenMaui Multi-Platform App** is for Android, iOS, Mac Catalyst, Windows and Linux (it needs the .NET MAUI workload); the other two templates are for Linux only. Choose .NET 11 or .NET 10 as the framework (with `dotnet new`, add `--Framework net10.0` for .NET 10). .NET 11 needs Visual Studio 2026 18.7 or later and the .NET 11 SDK; .NET 10 needs Visual Studio 2026 and the .NET 10 SDK or later. In a Linux-only project, the **WSL** launch profile runs and debugs the app in WSL (what it needs is in [vsix/README.md](../vsix/README.md)).

---

### How do I add Linux support to my existing MAUI project?

Each OS builds its own platforms, and Linux builds the plain target (`net11.0`). For a new app, the `openmaui-app` template has all of this; its [project file](../templates/openmaui-app/OpenMauiApp.1.csproj) is a complete example. These steps are for .NET 11. For .NET 10, use `net10.0` and the `10.0.*` packages.

**Step 1: Set the targets.** In the `.csproj`, replace the `TargetFrameworks` lines with these, keeping only the platforms your app has:

```xml
<TargetFrameworks Condition="$([MSBuild]::IsOSPlatform('windows'))">net11.0-android;net11.0-windows10.0.19041.0</TargetFrameworks>
<TargetFrameworks Condition="$([MSBuild]::IsOSPlatform('osx'))">net11.0-ios;net11.0-maccatalyst</TargetFrameworks>
<TargetFramework Condition="$([MSBuild]::IsOSPlatform('linux'))">net11.0</TargetFramework>
```

**Step 2: Turn off the MAUI workload on Linux.** Keep `SingleProject` as it is, and replace the `UseMaui` line with:

```xml
<UseMaui Condition="!$([MSBuild]::IsOSPlatform('linux'))">true</UseMaui>
```

**Step 3: Add the packages.** `$(MauiVersion)` comes from the workload, so give `Microsoft.Maui.Controls` a version:

```xml
<ItemGroup>
  <PackageReference Include="Microsoft.Maui.Controls" Version="11.0.20" />
  <PackageReference Include="OpenMaui.Hosting" Version="11.0.*" />
  <PackageReference Include="OpenMaui.Controls.Linux" Version="11.0.*" Condition="$([MSBuild]::IsOSPlatform('linux'))" />
</ItemGroup>
```

**Step 4: Add `Platforms/Linux/Program.cs`:**

```csharp
using Microsoft.Maui.Platform.Linux;

namespace MyApp;

public class Program
{
    public static void Main(string[] args)
    {
        var app = MauiProgram.CreateMauiApp();
        LinuxApplication.Run(app, args);
    }
}
```

**Step 5: Call `UseLinux()`** in `MauiProgram.cs`, after `.UseMauiApp<App>()`. It does nothing on the other platforms:

```csharp
using Microsoft.Maui.Platform.Linux.Hosting;

builder
    .UseMauiApp<App>()
    .UseLinux();
```

On Linux, `dotnet run` starts the app.

---

### Why doesn't Linux appear in Visual Studio's platform dropdown?

Visual Studio's MAUI tooling only shows platforms officially supported by Microsoft (.NET MAUI team). Linux is a community-supported platform through OpenMaui.

**Workarounds:**

1. **Use a separate Linux project** - Create a dedicated `MyApp.Linux` console project
2. **Use VS Code** - Better cross-platform support with command-line builds
3. **Use JetBrains Rider** - Excellent Linux and cross-platform support
4. **Command line** - `dotnet build -r linux-x64` works from any IDE

---

### How do I build for Linux from Visual Studio on Windows?

This is for Linux-only projects; a multi-platform project builds its Linux app on Linux (or in WSL). The project must say that its plain (`net11.0`) target is the Linux app; otherwise OpenMaui decides by the machine the build runs on, leaves out `Platforms/Linux` on Windows, and the build fails with `CS5001` (no `Main`). Projects from the 11.0.10.3 templates have this. Add it to an older project, and remove `Or !$([MSBuild]::IsOSPlatform('Linux'))` from the condition on its `Platforms\Linux` exclusion:

```xml
<PropertyGroup Condition="'$(TargetFramework)' != '' And !$(TargetFramework.Contains('-'))">
  <OpenMauiLinux>true</OpenMauiLinux>
</PropertyGroup>
```

**Option A: Command Line (Recommended)**

Open Terminal in VS and run:
```bash
dotnet build -c Release -r linux-x64
dotnet publish -c Release -r linux-x64 --self-contained
```

**Option B: Custom Build Profile**

1. Right-click solution → Properties → Configuration Manager
2. Create a new configuration called "Linux"
3. Edit project properties to set RuntimeIdentifier for this configuration

**Option C: WSL Integration**

If you have WSL (Windows Subsystem for Linux) installed:
```bash
wsl dotnet build
wsl dotnet run
```

---

### How do I debug Linux apps from Windows?

**Option 1: Remote Debugging**

1. Install `vsdbg` on your Linux machine
2. Configure remote debugging in VS/VS Code
3. Attach to the running process

**Option 2: WSL (Recommended for development)**

1. Install WSL 2 with Ubuntu
2. Install .NET SDK in WSL
3. Run your app in WSL with X11 forwarding:
   ```bash
   export DISPLAY=:0
   dotnet run
   ```
4. Use WSLg (Windows 11) for native GUI support

**Option 3: Virtual Machine**

1. Set up a Linux VM (VMware, VirtualBox, Hyper-V)
2. Share your project folder
3. Build and run inside the VM

---

## Project Structure

### What's the recommended project structure for cross-platform MAUI with Linux?

```
MyApp/
├── MyApp.sln
├── MyApp/                      # Shared MAUI project
│   ├── MyApp.csproj
│   ├── App.xaml
│   ├── MainPage.xaml
│   ├── Platforms/
│   │   ├── Android/
│   │   ├── iOS/
│   │   ├── Windows/
│   │   └── Linux/              # Add this folder
│   │       └── Program.cs
│   └── ...
└── MyApp.Linux/                # Optional: Separate Linux project
    ├── MyApp.Linux.csproj
    └── Program.cs
```

### Should I use a separate project or add Linux to my existing project?

**Add to existing project** if:
- You want a single codebase
- Your MAUI code is mostly XAML-based
- You're comfortable with conditional compilation

**Use a separate project** if:
- You want cleaner separation
- You need Linux-specific features
- You want independent build/deploy cycles
- Your team includes Linux specialists

---

## Build & Deploy

### How do I create a Linux executable?

```bash
# Self-contained (includes .NET runtime)
dotnet publish -c Release -r linux-x64 --self-contained -o ./publish

# Framework-dependent (smaller, requires .NET on target)
dotnet publish -c Release -r linux-x64 --no-self-contained -o ./publish
```

For ARM64 (Raspberry Pi, etc.):
```bash
dotnet publish -c Release -r linux-arm64 --self-contained -o ./publish
```

### How do I create a .deb or .rpm package?

We recommend using packaging tools:

**For .deb (Debian/Ubuntu):**
```bash
dotnet tool install -g dotnet-deb
dotnet deb -c Release -r linux-x64
```

**For .rpm (Fedora/RHEL):**
```bash
dotnet tool install -g dotnet-rpm
dotnet rpm -c Release -r linux-x64
```

**For AppImage (Universal):**
Use [AppImageKit](https://appimage.org/) with your published output.

**For Flatpak:**
Create a flatpak manifest and build with `flatpak-builder`.

---

## Common Issues

### "SkiaSharp native library not found"

Install the required native libraries:

**Ubuntu/Debian:**
```bash
sudo apt-get install libfontconfig1 libfreetype6
```

**Fedora:**
```bash
sudo dnf install fontconfig freetype
```

### "Cannot open display" or "No display server"

Ensure X11 or Wayland is running:
```bash
echo $DISPLAY        # Should show :0 or similar
echo $WAYLAND_DISPLAY # For Wayland
```

For headless/SSH sessions:
```bash
export DISPLAY=:0    # If X11 is running
```

### "libX11.so not found"

Install X11 development libraries:

**Ubuntu/Debian:**
```bash
sudo apt-get install libx11-6 libx11-dev
```

### App runs but window doesn't appear

Check if you're running under Wayland without XWayland:
```bash
# Force X11 mode
export GDK_BACKEND=x11
./MyApp
```

---

## IDE Recommendations

### What's the best IDE for developing MAUI apps with Linux support?

| IDE | Linux Dev | Windows Dev | Pros | Cons |
|-----|-----------|-------------|------|------|
| **VS Code** | ⭐⭐⭐ | ⭐⭐⭐ | Cross-platform, lightweight, great C# extension | No visual XAML designer |
| **JetBrains Rider** | ⭐⭐⭐ | ⭐⭐⭐ | Excellent cross-platform, powerful refactoring | Paid license |
| **Visual Studio** | ⭐ | ⭐⭐⭐ | Best MAUI tooling on Windows | No native Linux support |
| **Visual Studio Mac** | ⭐⭐ | N/A | Good MAUI support | macOS only |

**Our recommendation:**
- **Windows developers:** Visual Studio for Android/iOS/Windows, VS Code or command line for Linux builds
- **Linux developers:** JetBrains Rider or VS Code
- **Cross-platform teams:** VS Code with standardized build scripts

---

## Continuous Integration

### How do I set up CI/CD for Linux builds?

**GitHub Actions example:**

```yaml
jobs:
  build-linux:
    runs-on: ubuntu-latest
    steps:
    - uses: actions/checkout@v4
    - uses: actions/setup-dotnet@v4
      with:
        dotnet-version: '9.0.x'

    - name: Install dependencies
      run: |
        sudo apt-get update
        sudo apt-get install -y libx11-dev libfontconfig1-dev

    - name: Build
      run: dotnet build -c Release

    - name: Publish
      run: dotnet publish -c Release -r linux-x64 --self-contained -o ./publish

    - name: Upload artifact
      uses: actions/upload-artifact@v4
      with:
        name: linux-app
        path: ./publish
```

---

## Getting Help

- **GitHub Issues:** https://github.com/open-maui/maui-linux/issues
- **Discussions:** https://github.com/open-maui/maui-linux/discussions
- **Documentation:** https://github.com/open-maui/maui-linux/tree/main/docs

---

*Developed by [MarketAlly Pte Ltd](https://marketally.ai) • Lead Architect: David H. Friedel Jr.*
