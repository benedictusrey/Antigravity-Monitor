# Antigravity Monitor user guide

This guide covers v1.5.0. On Antigravity Desktop, the bundled Antigravity plugin exposes **Antigravity Monitor** directly inside the side panel and left sidebar via MCP Apps (`SessionStart` + `PreInvocation` token bridge) with zero relaunching needed. On Antigravity IDE and VS Code, the native VSIX extension shows a live status bar + dashboard (automatically bridging to the background companion on `127.0.0.1:4599` when needed — no IDE relaunch required).

## Install and update

Extract the complete companion ZIP. Install Node.js 22 or newer, then run the installer for your platform from that folder. Windows uses `Install Antigravity Monitor.cmd`; macOS uses `sh "Install Antigravity Monitor.command"`; Linux uses `sh "Install Antigravity Monitor.sh"`.

The installer copies a stable runtime, preserves settings, creates startup integration, and starts the companion. Re-run it to update an existing installation. It identifies the monitor before stopping a process on port 4599 and saves the previous runtime as a backup. Do not run it with administrator or sudo privileges.

Native editor extension installation depends on finding the editor CLI. If skipped, use **Extensions: Install from VSIX** inside the editor and select `antigravity-monitor-1.5.0.vsix`. Reload editor windows after installation.

macOS and Linux installation code is included, with native platform acceptance still pending. macOS installation requires a logged-in graphical session for the user LaunchAgent. Linux startup requires a desktop session that supports XDG autostart; it is not a system service.

Windows users can open **Install Antigravity Monitor.exe** for installation and **Antigravity Monitor.exe** for the dashboard. These branded launchers call the readable commands beside them; keep the package together. Installation adds a branded Start Menu shortcut. For a custom VSIX path, use the existing .cmd argument support; the EXE uses the package beside it.

## Enable the inline badge

The companion looks for `DevToolsActivePort` beneath each app's configuration directory and also probes `127.0.0.1:9222` (Antigravity Desktop) and `127.0.0.1:9223` (Antigravity IDE). On Antigravity Desktop, the pill anchors beside `Turbo`; on Antigravity IDE (`extensionView`), it sits inside `.agy-composer-footer` directly left of the Send button. On Windows, the companion and installer automatically keep Desktop (`9222`) and IDE (`9223`) shortcuts up to date across Start Menu, Desktop, and Taskbar pins.

If no endpoint is available, either click **Relaunch Antigravity with badge** right inside the Overview warning on **http://127.0.0.1:4599**, or quit Antigravity completely (in-app **Reload** keeps existing process flags) and relaunch it with a loopback remote-debugging port:

- **Windows:** Open **Antigravity (with Monitor)** from your Windows Start Menu (`Start Menu\Programs` or `Programs\Antigravity Monitor`), or run:

```cmd
"%LOCALAPPDATA%\Programs\antigravity\Antigravity.exe" --remote-debugging-port=9222 --remote-debugging-address=127.0.0.1
```

- **macOS** (for an app named Antigravity):

```sh
open -a Antigravity --args --remote-debugging-port=9222 --remote-debugging-address=127.0.0.1
```

On Linux, launch the actual white desktop executable with those same arguments. The executable name and installation path depend on its distribution. IDE and VS Code badges each need their own port, such as 9223 and 9224. An already-running Electron app may ignore new launch arguments.

For endpoints outside the standard port-file paths, start the companion manually:

```sh
node tools/monitor-server.mjs --no-open --cdp-port 9222,9223,9224
```

Do not run a second companion alongside the installed instance. Stop the installed instance before using alternate command-line settings. Never expose DevTools to a network interface; it grants control over local app pages.

## Read the monitor

The small composer snippet opens the Optical Glass detail card. The card shows the visible conversation, measured or estimated context against Antigravity's `512k` pre-compaction ceiling (with raw `1M` model capacity surfaced transparently and configurable via **Settings → Compaction ceiling**), estimated turns remaining, the model, both quota windows, reset countdowns, and freshness. Clicking **Dashboard ↗** opens **Antigravity Monitor** right inside your active session's right-hand side panel rather than jumping away to the standalone plugin view. **New thread** means there is no response context to measure yet. **Waiting** means the current selection has not been measured; it does not mean zero usage.

The model that produced a measured response stays attached to its token count. If you select another model for the next response, the badge chooses that model's quota group separately.

Quotas normally refresh every five seconds. A failed request or an observation older than 12 seconds is marked cached. Values older than 30 seconds or past reset become unavailable. Retry delays increase to 10, 20, and 30 seconds after failures. Opening Antigravity's Usage menu is not required.

## Customize the snippet

Expand **Customize snippet** in the card, or open **Settings** in the companion dashboard. Choose any of these fields:

| Field | Display |
|---|---|
| Context used | Current context percentage or token count. |
| Context remaining | Tokens left in the measured context window. |
| 5-hour quota | Remaining allowance for the selected model group. |
| Weekly quota | Remaining weekly allowance for that group. |
| Model name | Model identity. |
| Reset countdowns | Reset times beside selected quota fields. |
| Output tok/s | Measured output generation speed (`tok/s`). |

Changing a field enables Custom mode. Essentials shows the core context reading; Full adds remaining context. Hiding all fields leaves a **Monitor** button. Changes preview immediately; allow a few seconds for the companion's debounced disk save before terminating it forcibly.

Native editor settings apply to that editor's status bar. They are separate from companion preferences.

## Dashboard

- **Overview:** context gauge, token composition breakdown (including cache hit percentage), quota pools, connected apps and running threads, growth chart, and locally observed usage.
- **Threads:** parent conversations and nested child subagents with instant search, running/top-level filters, and one-click pinning or auto-following.
- **Models:** auto-discovered backend models grouped by quota pool with context capacities and live reset countdowns.
- **Settings:** display preferences, warning threshold, pre-compaction context ceiling (`compactionLimitTokens`, default `512,000`; set `0` for raw model capacity), response limits, snippet customization, backend selection, and local diagnostics.

Use arrow keys (or number keys `1`–`4`) to move between tabs, `/` to jump directly into thread search, `T` to toggle theme, and `R` to refresh readings. The inline card closes with Escape or an outside click. On Windows, clicking the tray icon opens a new Antigravity session with **Antigravity Monitor** standby in its right-hand side panel, while right-clicking also offers **Open Antigravity (Active Thread)** and **Open Monitor Dashboard**.

## Storage and startup

| Platform | Data | Runtime | Startup |
|---|---|---|---|
| Windows | `%LOCALAPPDATA%\Antigravity Monitor` | `app` beneath data | Windows Startup shortcut and `HKCU\...\Run` entry (both run `Antigravity Monitor.exe --companion` without a console window), the `AntigravityMonitor` logon task, and editor extension activation. Startup errors are logged to `companion-error.log`. |
| macOS | `~/Library/Application Support/Antigravity Monitor` | `app` beneath data | `~/Library/LaunchAgents/io.github.benedictusrey.antigravity-monitor.plist`. |
| Linux | `$XDG_STATE_HOME/antigravity-monitor` or `~/.local/state/antigravity-monitor` | `$XDG_DATA_HOME/antigravity-monitor/app` or `~/.local/share/antigravity-monitor/app` | `$XDG_CONFIG_HOME/autostart/antigravity-monitor.desktop` or `~/.config/autostart/antigravity-monitor.desktop`. |

Data includes `state.json`, logs, and upgrade backups. Native editors keep their own settings and usage in their extension storage. Moving or removing Node.js can break an installed startup entry; re-run the installer afterward.

On macOS/Linux, installers automatically search standard `node` paths (Homebrew, `/usr/local`, `/snap/bin`, Volta, fnm, nvm), install the native VSIX into detected editors (`antigravity-ide`, `code`, `code-insiders`), and on Linux add `~/.local/share/applications/antigravity-monitor.desktop`. Options: `--no-autostart`, `--no-extensions`, `--no-start`, `--uninstall`, `--vsix <path>`. Uninstall stops the identified companion and removes its startup entry while retaining data and runtime for manual recovery. Remove native editor extensions through their Extensions view separately.

On Windows, use the **Start on Boot** toggle in the system tray context menu (or run **Antigravity Monitor_Uninstaller.exe** / **Uninstall Antigravity Monitor** from Start Menu) to manage sign-in startup entries cleanly. Keep `state.json` and backups if you want to retain usage (automatically kept for 120 days) and preferences.

## Troubleshooting

| Problem | Check |
|---|---|
| No badge | Open **Settings -> Actions & diagnostics** (`Inline badge`), or click **Relaunch Antigravity with badge** in Overview. An in-app Reload keeps `--remote-debugging-port` off; native IDE/VS Code status bars do not need DevTools. |
| No backend | Start the app and open its agent UI. On Linux check `lsof` or `ss` availability and process permissions. |
| Quota unavailable | Backend connectivity, supported quota RPC, and whether the selected model maps to a known group. Refresh retries immediately. |
| Port 4599 occupied | Identify the existing service. Installers refuse unrelated owners; do not kill an unknown process. |
| New settings do not survive | Allow the save debounce to finish, check write permissions and logs, then retry. |
| Native extension still looks old | Reload that editor's window after installation. |
| macOS/Linux startup missing | Confirm a graphical user session, the startup file, the absolute Node path, and logs. Native acceptance is still pending. |

See [SUPPORT.md](SUPPORT.md) for a useful bug report and [PRIVACY.md](PRIVACY.md) before sharing diagnostics.
