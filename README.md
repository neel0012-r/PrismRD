# PrismRD

A lightweight, standalone RenderDragon shader manager for **Minecraft Bedrock Edition** on Windows.

Built as a single **~140 KB** native executable powered by GPU-accelerated DirectWrite (WPF) — no installers, no runtimes, and minimal RAM usage.

## Features

- **Clean DirectWrite UI** — Crisp, hardware-accelerated dark monochrome interface with smooth animations and custom slim scrollbars.
- **One-Click Apply & Restore** — Safely extracts Windows RenderDragon `.material.bin` files, backs up vanilla files automatically, and restores anytime.
- **Live Compatibility Scanner** — Automatically checks every `.mcpack` / `.zip` in `MCPACKS/` and tags it as `READY`, `MOBILE ONLY`, or `UNSUPPORTED`.
- **Active Shader Tracking** — Clearly displays the `CURRENTLY APPLIED` badge and live status line for the active shader pack.
- **Drag & Drop Import** — Drop any `.mcpack` or `.zip` directly onto the window to import and scan it immediately.
- **Curated Compatible Shaders List** — Ranked from vibrant visuals down to ultra-lite FPS packs with verified CurseForge texture-pack links.
- **Auto-Backup & Restore Dashboard** — Track vanilla backup count, date, last applied shader, and modified files.
- **Built-in Tools** — Quick access to **IObit Unlocker**, VirusTotal file scanning, temp cache cleanup, and launching Minecraft Bedrock.
- **Fully Standalone** — Automatically creates its own `MCPACKS/`, `MATERIALS/`, `Backups/`, and `.settings/prismrd.ini` folders on first launch.

## Requirements

- **Windows 10 / 11 (64-bit)**
- **Minecraft Bedrock Edition** (Microsoft Store / UWP)
- **IObit Unlocker** — Required by Windows to replace files inside `WindowsApps/`. If not installed, PrismRD displays a direct download button.
- *(Optional)* `modules/material-updater.exe` — Enables automatic material version compatibility updates if present.

## Quick Start

1. Download **`PrismRD.exe`** from the Releases page and place it in any folder (e.g., `C:\PrismRD\`).
2. Run **`PrismRD.exe`**.
3. Drag & drop a Windows RenderDragon `.mcpack` shader pack onto the window (or click **`+ Add`**).
4. Select the pack and click **`Apply Shader`**.
5. Launch Minecraft Bedrock (keep Minecraft closed while applying or restoring).

## Building from Source

PrismRD compiles directly with the built-in Windows C# compiler (`csc.exe`) — no Visual Studio required:

```bat
build.bat
```

This produces a single standalone **`PrismRD.exe`** in the repository folder.

## License

Released under the [MIT License](LICENSE).

## Disclaimer

PrismRD is an independent open-source utility and is not affiliated with Mojang Studios, Microsoft, or CurseForge. Always back up your game files and scan third-party shader packs before use.
