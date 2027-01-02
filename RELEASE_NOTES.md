# Antigravity Monitor v1.5.0

Antigravity Monitor v1.5.0 delivers a full correctness, performance, and UI/UX upgrade across all four surfaces — **Monitor Dashboard** (Antigravity Desktop MCP App, Companion, Antigravity IDE), **Inline Composer Tooltip Card**, **IDE Status Bar Hover Tooltip**, and **Native Windows 11 Tray Flyout** — alongside live **context headroom (`~N turns left`)** telemetry.

## Highlights

- **Context Burn Rate & Headroom (`~N turns left`):** Computes recent positive context growth per turn (ignoring compression drops and model switches) and shows estimated turns remaining across the Dashboard, Inline Composer Card, IDE Status Bar Hover, and Windows Tray Flyout.
- **Redesigned Inline Composer Tooltip Card (`VERSION = 33`):** Theme-adaptive `372px` popover with recessed hero context surface, warning tick, 4-segment token breakdown bar (`Fresh / Cache / Write / Out`), `Cache hit %`, `tok/s`, 2-column `5-hour` & `Weekly` quota tiles, clean `Fields` chip drawer (single-key setting writes), WCAG AA light/dark chip contrast, `:focus-visible` rings, and flicker-free live updates.
- **Elevated Monitor Dashboard & Zero-Flicker Live Tick:** Layered optical depth with top specular catch-lights, recessed wells, WCAG AA contrast (`>= 7.1:1`), compact `mcp-app` side-pane ergonomics, segmented `Display detail` control, `/` thread-search shortcut, VS Code / IDE `vscode-light` detection, and in-place countdown/age ticking without 1-minute DOM teardowns.
- **Interactive IDE Status Bar Hover Tooltip:** 10-segment visual Unicode gauges (`▰▰▰▰▰▱▱▱▱▱`), headroom & cache hit metrics, and allowlisted clickable actions (`Open dashboard`, `Refresh`, `Switch backend`) while keeping untrusted titles strictly escaped.
- **DPI-Scaled Native Windows 11 Tray Flyout:** Scales cleanly at 100%–200% Windows DPI, auto-dismisses on click-outside with a 250ms tray-toggle bounce guard, adds a header **Pin** (`P`) toggle, 4-segment token breakdown bar, and live **Copy** (`C`) action replacing accidental permanent `Relaunch IDE`.
- **Reliability & Pricing Fixes:** Date-anchored historical pricing (fixing `2027-01-01` rate-boundary drift), VSIX companion-bridge auto-unfreeze + generation guard, MCP App disk bucket/config merge protection, manual theme override preservation, and hidden-tab polling pause.

## Install

Platform-specific universal packages (**Antigravity-Monitor-1.5.0-windows.zip**, **Antigravity-Monitor-1.5.0-macos.zip**, **Antigravity-Monitor-1.5.0-linux.zip**) and the combined **Antigravity-Monitor-1.5.0-companion.zip** include the runtime, bundled Antigravity plugin, **antigravity-monitor-1.5.0.vsix**, and native installers (`Install Antigravity Monitor.exe` / `.cmd`, `Install Antigravity Monitor.command`, `Install Antigravity Monitor.sh`, `Antigravity Monitor_Uninstaller.exe`) with executable permissions preserved for macOS/Linux. Node.js 22+ is required. Compare hashes against `SHA256SUMS.txt` before installation.

To upgrade an existing installation, extract the v1.5.0 package and run the installer from that folder. It preserves `state.json` and backups, updates the Antigravity plugin bundle and VSIX, refreshes sign-in entries, and restarts the companion cleanly.

## Verification and limits

Windows verification for this release includes TypeScript compilation, `esbuild` bundling of `media/mcp-app-bridge.js`, **272 / 272** automated unit and integration tests (`npm test`), rebuilt Windows launcher/uninstaller/flyout checks at `v1.5.0` metadata (`scripts/check-windows-launchers.ps1`), VSIX packaging (`antigravity-monitor-1.5.0.vsix`), and release archive + `SHA256SUMS.txt` generation under `release/v1.5.0/`. Native macOS and Linux runtime execution remain unverified on physical hardware.
