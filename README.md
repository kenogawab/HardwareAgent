# HardwareAgent

[日本語](README.ja.md)

HardwareAgent lets you design hardware with an AI agent (Claude Code, Codex, etc.) and **see, point at and fix** the result.

- The AI writes the design into a folder: 3D parts (STL), schematics (SVG), parts lists (CSV), charts (PNG) and its reply (Markdown).
- The HardwareAgent window shows them as tabs. Click a spot, write a comment, and tell the AI "fix it".
- The rules the AI follows (accuracy, sources, how to show things) are already inside the design folder. You do not need to read them.

> **Designs made by an AI must be checked by a person before you build or use them.
> HardwareAgent comes with no warranty (see [LICENSE](LICENSE)).**

## Install (Windows 10/11, x64)

1. Download `HardwareAgent-<version>-win-x64.zip` and `SHA256SUMS.txt` from [Releases](https://github.com/kenogawab/HardwareAgent/releases).
2. (Recommended) Check the SHA-256. In PowerShell, in the download folder:
   ```powershell
   Get-FileHash .\HardwareAgent-<version>-win-x64.zip -Algorithm SHA256
   ```
   If the `Hash` matches the line for the zip in `SHA256SUMS.txt` (upper/lower case does not matter), the file was downloaded without damage.
3. Unzip it anywhere and open `HardwareAgent.exe`. There is no installer. The window keeps its settings in `%LOCALAPPDATA%\HardwareAgent`.
4. The exe is **not signed**, so Windows may show "Windows protected your PC".
   Choose **More info** → **Run anyway**.

The window uses Microsoft Edge WebView2, which is part of Windows 11. Some Windows 10 PCs do not have it.
If it is missing, the window tells you where to get it.

You also need an AI agent that can work in a folder, such as [Claude Code](https://claude.com/claude-code) or Codex.
The AI may install the tools it needs for a design (for example Python's build123d or KiCad).

## Remove

1. Delete the folder where you unzipped `HardwareAgent.exe`, and `%LOCALAPPDATA%\HardwareAgent`.
2. If you pressed **Open .haproj files with this window**, also delete these two keys in Registry Editor (regedit):
   `HKEY_CURRENT_USER\Software\Classes\.haproj` and `HKEY_CURRENT_USER\Software\Classes\HardwareAgent.Project`.

## Your first design

1. In the window, press **Start a new design** and choose a name and a place. A design folder is created and opened.
2. Copy the command shown in the window (for example `cd -LiteralPath '<folder>'; claude`), paste it into PowerShell, and tell the AI what you want to make.
3. When the AI writes the shapes, they appear in the window.
4. Click the spot you want changed, write a comment and save the mark.
5. Tell the AI "fix it". It reads your marks, fixes them, and writes its reply in `answer.md`.

To open a design again, use **Open folder**, or press **Open .haproj files with this window** once and then double-click `<name>.haproj`.
The window starts in your Windows display language (Japanese if Windows is in Japanese, otherwise English). To switch, press **日本語** (or **English**) at the top right.

Your design stays in its folder on your PC. Git and GitHub are optional: the AI asks once whether to keep a history with git (so you can say "undo"), and it uploads (pushes) only when you ask.

## The project file (.haproj)

Each design folder has one `<name>.haproj` (JSON) that lists the tabs the window shows.
How to write it: [rules/hardware.md §2](https://github.com/kenogawab/HardwareAgent/blob/main/rules/hardware.md) (Japanese). Example: [examples/](https://github.com/kenogawab/HardwareAgent/tree/main/examples).

## What is in this repository

| Path | What |
|---|---|
| `app/` | The Windows window (C#, WPF + WebView2) |
| `viewer/index.html` | What the window shows |
| `rules/hardware.md` | The rules the AI follows (source of `template/CLAUDE.md` and `template/AGENTS.md`) |
| `template/` | A new design folder. `python3 scripts/build_template.py` builds it from the rules |
| `examples/` | An example design |

## License

- HardwareAgent: [MIT](LICENSE). The name "HardwareAgent" is not covered by the MIT License: see [TRADEMARKS.md](TRADEMARKS.md)
- `template/` (copied into your design folders): [MIT No Attribution (MIT-0)](https://opensource.org/license/mit-0). Your designs carry no conditions from HardwareAgent, and no license file is copied: you choose the license of your own design
- Third-party components: [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt)
