# FoxColor

**A portable True Color replacement for Windows laptops** — an **MSI True Color alternative** that keeps working when the vendor app is broken or missing. One exe, nine color modes with per-mode brightness / contrast / gamma / RGB / temperature, plus a built-in **FoxClamp** gamut clamp (sRGB / Display P3 / AdobeRGB) that generates ICC profiles with MHC2 tags from the panel's EDID — no third-party tool required.

[Download](../../releases) · [Screenshots](#screenshots) · [中文](../README.md)

![License](https://img.shields.io/badge/license-MIT-blue)
![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-0078d4)
![Version](https://img.shields.io/badge/version-3.12-green)

Keywords: MSI True Color replacement, True Color alternative, color management, ICC profile, gamma ramp, gamut clamp, sRGB, Display P3, AdobeRGB, color temperature, laptop display, Windows 11, portable, tray app, HDR.

## Why

MSI laptops ship with True Color, and it breaks often: after a driver update, a Windows feature update, or a panel swap, modes stop responding because the bundled data does not match the panel. Existing open-source tools each cover one piece:

- **ColorControl** is powerful but requires installation and profile/trigger setup;
- **LightBulb** only does blue-light reduction;
- **novideo_srgb / msovideo_srgb** only clamp gamut, with no mode UI;
- **Twinkle Tray / Monitorian** only control brightness.

FoxColor does three things: **one row of mode buttons, per-mode tuning, and a built-in gamut clamp** — in a single portable executable.

## Built-in clamp (FoxClamp)

Since v3.0 you do not need msovideo_srgb:

1. Read the panel's native primaries from EDID (white forced to D65).
2. Compute the target → native 3×3 matrix.
3. Generate an ICC v4 profile (rXYZ/gXYZ/bXYZ, TRC, chad, wtpt, lumi, MHC2).
4. Install and associate it with the display; Windows applies the gamut transform when compositing.

Compared with msovideo_srgb's profiles: primaries / white point / TRC agree within 0.0002, the MHC2 matrix within about 1% (msovideo applies an extra iterative optimization; visually indistinguishable).

Settings → **Clamp engine**:

| Engine | Notes |
|---|---|
| **FoxClamp (built-in)** | Default. No external process, no tray icon, target switch ≈ 0.15–0.25 s |
| msovideo (external) | Compatibility option; install msovideo_srgb separately |
| Off | No gamut limiting |

## Who it is for

| Good fit | Not a fit |
|---|---|
| MSI laptop whose True Color is broken or missing | Hardware calibration, 3D LUT, HDR grading (use DisplayCAL / dwm_lut) |
| Quickly switching gamma/temperature between gaming, movies, office, night | Per-application automatic profiles (use ColorControl) |
| No vendor bloatware, no admin rights | Multiple displays with independent settings (primary only today) |
| Real sRGB / P3 / Adobe gamut without driver hacking | iGPU-only machines without ICC/MHC2 support |

## Screenshots

![Panel](panel.png)

![Custom tuning](panel-adj.png)

## Features

- **9 modes**: Gamer / Blue-light / sRGB / AdobeRGB / Display P3 / Office / Movie / Custom / Native
- **Per-mode tuning**: brightness, contrast, gamma, RGB gains, color temperature; values are stored per mode
- **Built-in FoxClamp clamp**: sRGB / P3 / AdobeRGB, follows the active mode
- **Native mode**: identity LUT + clamp off, panel's native wide gamut (True Color's Gamer equivalent)
- **Restore best settings**: sRGB + clamp on + reset all tuning
- **Tray resident**: double-click opens the panel, right-click switches modes; optional autostart
- **Auto re-apply** after sleep, unlock, display changes and driver reloads
- **Mode guide** inside the app (Settings → Mode guide)
- **Update UX**: download progress/cancel, skip this version, window position remembered
- **Global hotkeys**: Ctrl+Alt+1..9 switch the 9 modes (toggle in Settings)
- **Clamp fallback**: if FoxClamp fails, falls back to msovideo with a tray notice
- **HDR detection**: when HDR is on, an amber note says the LUT is ignored, so modes do not look broken
- **Auto-update**: Help → Check for updates; silent daily check, shown as an amber pill at the top-right (no popup); click it to download and restart. Downloads are SHA-256 verified; if the folder is read-only, the download page opens instead
- **Support the developer**: built-in reward page, completely optional
- Chinese and English UI (`--lang en`)
- Single file, portable, no admin rights

## Download

Grab `FoxColor.exe` from [Releases](../../releases) and run it. No installer.

The built-in clamp needs nothing else. The external engine (optional) requires [msovideo_srgb](https://github.com/guzenco/msovideo_srgb/releases).

## Requirements

- Windows 10 / 11 (x64)
- .NET Framework 4.x (included with Windows)
- No admin rights; settings live in `%APPDATA%\FoxColor\` and HKCU
- Built-in clamp needs EDID primaries (almost all laptop panels have them); otherwise it falls back to a DCI-P3 approximation

## Modes

| Mode | Brightness | Contrast | Gamma | Temp | Notes |
|---|---|---|---|---|---|
| Gamer | 100 | 112 | 92 | 7000K | More contrast, lower gamma; clearer shadows |
| Blue-light | 93 | 95 | 105 | 5500K | Warmer and dimmer for the evening |
| sRGB | 100 | 100 | 100 | 6500K | Standard, identity LUT |
| AdobeRGB | 100 | 100 | 100 | 6500K | Gamut mode, clamp target Adobe |
| Display P3 | 100 | 100 | 100 | 6500K | Gamut mode, clamp target P3 |
| Office | 102 | 96 | 97 | 6500K | Slightly brighter, lower contrast |
| Movie | 98 | 110 | 105 | 6800K | Warm, punchy |
| Custom | 100 | 100 | 100 | 6500K | Starts from identity |
| Native | 100 | 100 | 100 | panel native | Identity LUT + clamp off, native wide gamut |

Slider values are the actual parameters: brightness/contrast 50–150, gamma 70–130, RGB 80–120, temperature 4000–10000K.

See [docs/modes-guide.md](docs/modes-guide.md) for when to use which mode and gamut.

## LUT vs gamut

- **LUT (gamma ramp)**: gamma, temperature, brightness, contrast, per-channel gains — the panel's own tuning.
- **Gamut**: sRGB / P3 / AdobeRGB are color spaces; a LUT cannot change them. FoxClamp does a real gamut transform through an ICC profile with an MHC2 tag.

> Note: AdobeRGB / P3 only look right in color-managed applications. Games and most programs output sRGB; forcing P3/Adobe makes them oversaturated.

## CLI

```
FoxColor.exe                 start (tray)
FoxColor.exe -minimize       start hidden
FoxColor.exe --diag          diagnostics
FoxColor.exe --lang zh|en    switch UI language
FoxColor.exe --set-mode <id> set the mode used at next start
FoxColor.exe --engine msovideo|foxclamp|off
FoxColor.exe --clamp status|on|off
FoxColor.exe --autostart on|off
FoxColor.exe --capture-ramp <csv>
FoxColor.exe --ramp-info <csv>
FoxColor.exe --dump-mode-ramp <mode> <csv>
FoxColor.exe --check-update
FoxColor.exe --clamp-gen <target> <csv>
```

## Build from source

```powershell
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe `
  /win32manifest:app.manifest /win32icon:foxcolor.ico /resource:foxcolor.ico,foxcolor.ico `
  /out:FoxColor.exe /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll FoxColor.cs
```

Or run `build.ps1`.

## FAQ

**Does switching sRGB / P3 / Adobe cause a black screen?** No. v3.0+ only changes the ICC association; about 0.15–0.25 s, no restart (the external msovideo engine still restarts the tool).

**Do I still need msovideo?** No. FoxClamp handles sRGB/P3/Adobe; msovideo is a compatibility option.

**Blue-light mode looks too warm?** It uses a 5500K white point; that is expected.

**How do I uninstall?** Delete the exe and turn off autostart from the tray menu. Nothing is written to system directories.

**True Color ignores mode clicks?** The bundled data often does not match the panel. Example: the GE76 12UHS factory QHD 240Hz panel is `BOE09F9` (NE173QHM-NZ1); if the machine has `BOE0A69` (NE173QHM-NZ2), True Color finds no matching LUT and does nothing.

## Compared with similar tools

| | FoxColor | MSI True Color | ColorControl | LightBulb | novideo_srgb |
|---|---|---|---|---|---|
| Portable, single file | ✅ | ❌ preinstalled | ❌ install | ❌ install | ✅ |
| One-click modes | ✅ 9 | ✅ 7 | ⚠️ profiles/triggers | ❌ | ❌ |
| Per-mode tuning | ✅ | ⚠️ partial | ✅ | ❌ temp only | ❌ |
| Real gamut clamp | ✅ **built-in** | ✅ | ❌ | ❌ | ✅ |
| Chinese UI | ✅ | ✅ | ❌ | ⚠️ | ❌ |

## Roadmap

- **Multi-monitor support** (deferred): per-display mode, tuning and clamp target. Design and test plan kept in [docs/multimon-plan.md](docs/multimon-plan.md).
- **Matrix optimization** (evaluated, not adopted): difference vs msovideo's OptimizeMatrix is below 0.86 ΔE, under the just-noticeable threshold. Method and decision in [docs/matrix-optimization.md](docs/matrix-optimization.md).

## License

MIT (see LICENSE). No msovideo_srgb code is included or required; the external engine is only invoked as an optional compatibility path.


















