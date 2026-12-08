# olcPixelGameEngine3 C# (.NET Framework 4.x)

A lightweight, portable, and high-performance recreation of **olcPixelGameEngine v3.00** written from scratch in **C# 5 (.NET Framework 4.x)** with zero external dependencies.

It enables creating 2D retro games and prototypes with direct pixel-level access, 64-bit unrolled software rendering (`unsafe` + `StretchDIBits` + `DwmFlush`), multi-layer support, Alpha blending, sprite rotation, and a built-in **Editor Mode / Interactive Console**.

---

## Key Features

* **100% Portable:** Compiles directly into a single standalone `.exe` (~30–50 KB) or as a reusable `OlcPGE3.dll` using the `csc.exe` compiler built into Windows (no extra runtime installation required).
* **High Performance:** Memory-pinned 32-bit pixel buffer (`GCHandle`), 64-bit unrolled memory clears and fills (`ulong*`), tear-free DWM synchronization, and a 1ms-precision `TargetFPS` frame limiter.
* **Complete 2D Drawing:** Geometric primitives (`Pixel`, `Line`, `Rect`, `FilledRect`, `Circle`, `FilledCircle`, `Triangle`, `FilledTriangle`), affine transformations (`WorldOffset`, `WorldRotate`, `WorldScale`), sprites (`Image`, `ImageRegion`, `RotatedImage`), blending modes (`Normal`, `Mask`, `Alpha`), and built-in retro font (`ClassicFont`).
* **Layers & Embedded Resources:** Support for multiple independent screen layers (`CreateLayer`, `EnableLayer`) and loading images from disk (`Image.FromFile`) or embedded directly inside the `.exe` (`Image.FromResource`).
* **C# Port Additions:**
  * Hot-swapping between windowed and borderless fullscreen modes at runtime (`Alt + Enter` and `IsFullScreen`).
  * **Built-in Editor Mode / Console (`F1`):** Inspection grid overlay (`grid`), live cursor `(X, Y)` and `RGBA` pixel inspector, command history, and custom game commands (`OnConsoleCommand`).

---

## Project Structure

| File | Description |
| :--- | :--- |
| `Primitives.cs` | Core types: `Pixel` (32-bit ARGB, HSV, Blend), `Colour` palette, `Vi2d` & `Vf2d` vectors, and `PixelMode`. |
| `Graphics.cs` | Memory-pinned `Image` management, `ImageRegion`, `LayerDesc`, and built-in `ClassicFont`. |
| `Input.cs` | `Keyboard` and `Mouse` state tracking (`Pressed`, `Held`, `Released`, and scroll wheel). |
| `Draw.cs` | 2D software rasterizer, affine transforms, sprite rotation, and Alpha blending. |
| `PixelGameEngine.cs` | Main loop, Win32/WinForms windowing, tear-free GDI blitting, layer compositing, and Console/Editor. |

---

## Building (Windows / PowerShell)
P.S: This dotnet compiler doesn't distribute the runtime in the compiled applications, because all the PCs with Windows 10 and 11 haves pre-installed this dotnet runtime/compiler. So you don't need to worry about the licenses or the size of the application.

No Visual Studio or NuGet packages required. Compile directly with the .NET Framework 4.x compiler included in Windows:

### 1. Build into a single portable `.exe`
```powershell
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /unsafe /optimize+ /target:winexe /out:Game.exe *.cs
```

### 2. Build with embedded resources (images packed inside the `.exe`)
```powershell
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /unsafe /optimize+ /resource:sprite.png /target:winexe /out:Game.exe *.cs
```

### 3. Build the engine as a standalone library (`OlcPGE3.dll`)
```powershell
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /unsafe /optimize+ /target:library /out:OlcPGE3.dll (Get-ChildItem *.cs -Exclude Program.cs)
```
Then compile any game against the DLL (without needing `/unsafe`):
```powershell
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /optimize+ /target:winexe /r:OlcPGE3.dll /out:Game.exe Program.cs
```
---

## Basic Usage Example

```csharp
using System;
using Olc;

class MyGame : PixelGameEngine
{
    private float _x = 128f;

    public MyGame()
    {
        AppName = "My First Game";
    }

    public override bool OnUserCreate()
    {
        return true;
    }

    public override bool OnUserUpdate(float dt)
    {
        var draw = GetDraw();
        var kb = GetKeyboard();

        if (kb.GetKey(Key.Escape).Pressed) return false;
        if (kb.GetKey(Key.Left).Held)  _x -= 100f * dt;
        if (kb.GetKey(Key.Right).Held) _x += 100f * dt;

        draw.Clear(Colour.VeryDarkBlue);
        draw.FilledCircle(new Vf2d(_x, 120f), 12f, Colour.Yellow);
        draw.String(new Vf2d(8, 8), "HELLO PGE3 C# - FPS: " + FPS, Colour.White);

        return true;
    }

    [STAThread]
    static void Main()
    {
        var game = new MyGame();
        if (game.Construct(256, 240, 3, 3, false))
            game.Start();
    }
}
```

### Built-in Runtime Shortcuts
* **`F1`**: Toggles the Interactive Console / Editor Mode (built-in commands: `help`, `clear`, `fps`, `layers`, `grid`, `quit`).
* **`Alt + Enter`**: Toggles between windowed and borderless fullscreen mode.

---

## Licensing & Compliance

This project combines two permissive, compatible licenses that must be respected when distributing source code or compiled binaries:

1. **C# Source Code — Boost Software License 1.0 (BSL-1.0):**
   * All original C# implementation code in this repository is licensed under the **BSL-1.0**. It permits free or commercial use, copying, modification, and distribution without requiring source code disclosure for compiled binary executables, provided the copyright notice and license text are preserved in source distributions.

2. **API Design, Architecture & Built-in Font (`ClassicFont`) — OLC-3 License:**
   * This project is an independent recreation inspired by **olcPixelGameEngine** (`Copyright 2018-2026 OneLoneCoder.com`) and embeds its original monospace font bitmap table (`ClassicFont`), which is governed by the **OLC-3** license terms:
     * **Source Code vs. Binary Distributions:** When redistributing source code (such as this repository), both the original copyright notice (`Copyright 2018-2026 OneLoneCoder.com`) and the full OLC-3 license text must be included. When distributing compiled executables (`.exe` / `.dll`) only, attaching the legal text is not required, provided a visible credit is displayed in the application (included by default in the window title bar).
     * **Non-misrepresentation:** This repository is an unofficial C# port and must not be represented as the official C++ project by OneLoneCoder.
     * **OLC-3 TL;DR Beginner Exception:** In the original header's informal *TL;DR*, OneLoneCoder includes a practical exception for learners and hobbyists who are unsure how to handle open-source licenses: if you are simply learning or experimenting and don't know what to do with the legal text, simply giving visible credit to `OneLoneCoder.com` and not claiming the original design as your own is sufficient (though formal public repositories must still include the full license text).
