# v1.5.0 interface and visual design

The main question is: does this reading belong to the conversation on screen, and how close is the session to compaction?

Objects: a renderer, its backend port, visible conversation identity, parent/subagent hierarchy, context used/remaining against the active `512k` pre-compaction ceiling (with raw `1M` model capacity surfaced transparently), estimated turns remaining (`~N turns left` / `~999+`), output speed (`tok/s`), token composition (fresh input, cache read, cache write, output), measurement source, model quota pool, weekly account quota, and reading time. New thread, switching, unknown selection, disconnected (`Standby`), authorization needed, and measured conversation are separate states. Missing readings never mean zero usage or full quota.

Chosen direction: **70 / 20 / 10 precision fusion** — 70% Swiss Precision Instrument (`1px` architectural hairlines, strict `4px/8px` cadence, `tabular-nums` monospace telemetry, zero decorative eyebrows), 20% Tactile Hardware Studio (recessed gauge troughs, concentric radii `10px / 6px / 5px` dashboard and `14px / 10px / 8px` composer popover, calibrated ruler ticks, segmented controls), and 10% Atmospheric Optical Glass (subtle top radial studio illumination on the Hero Context stage, Plane 05 `backdrop-filter: blur(18px) saturate(145%)` with opaque legibility fallback on Composer Card `v34`, `1px` specular catch-light borders). Host `--vscode-*` overrides stay intact for dark, light (`vscode-light`), and high-contrast themes.

Tokens: dark ground `#0a0c11`, surface `#121620`, elevated `#171c29`, alt `#0e1119`, border `#222938`, rule `#1a202d`, text `#f2f5fa`, muted `#9aa3b5` (`7.13:1` AA), accent `#559bf0`; light ground `#f1f4f9`, surface `#ffffff`, alt `#f4f7fc`, border `#d5dde9`, rule `#e4eaf3`, text `#101623`, muted `#4b5568` (`7.50:1` AA), accent `#145cd0`. Tabular figures everywhere; no remote fonts, GPU-only motion (`transform`, `opacity`), and full `prefers-reduced-motion: reduce` support.

Wide viewports pair the `44px` context figure (`34px` in compact `mcp-app` / `panel=1` side panels), `512.0k ceiling` badge, `13px` recessed `scaleX` ruler (with quarter, `warn`, and `crit` ticks), `~N turns left` headroom pill, and 4-segment composition bar flush against side-by-side `5-hour` / `Weekly` quota gauges, followed by a 4-cell KPI strip (`Output speed`, `Cache hit ratio`, `Session API equiv.`, `Observed today`) and a balanced `Session ledger` / gradient `Daily usage` split. Live countdowns and activity ages tick in place without DOM teardowns.

The inline composer popover (`VERSION = 34`, `372px`) opens as a Plane 05 Optical Glass card anchored above the composer pill with batched `(left, top)` position tracking:

    Account / App               source chip
    Conversation title / New thread
    Context percentage          Used / 512.0k
                                512.0k ceiling · 1.0M raw
    Recessed progress bar + warn tick
    Remaining                   ~N turns left
    4-segment breakdown bar (with hover titles) + Cache hit / tok/s
    [ 5-hour quota tile ]       [ Weekly quota tile ]
    Model / Quota model / Updated
    Essentials | Full | Custom  Fields ▾
    Dashboard ↗ (side panel)    Copy   Refresh

Clicking **Dashboard ↗** opens or focuses **Antigravity Monitor** strictly inside the active session's right-hand auxiliary side panel (never jumping away to the left-sidebar global plugin view). On Windows, left-clicking the system tray opens a fresh Antigravity session with **Antigravity Monitor** standby in its side panel, while **Open Monitor Dashboard** toggles the DPI-scaled native Win32 / GDI+ flyout (clipped rounded breakdown bar, subtle hero top gradient, Pin toggle, Copy action, 250ms click-outside debounce).

Both quota windows use the local `RetrieveUserQuotaSummary` request verified in Antigravity. Gemini and Claude/GPT groups remain separate, polling every five seconds with independent freshness and expiry (30s or at reset). Seven native checkbox controls customize the inline snippet (`Fields ▾` / Settings) with single-key writes; Essentials and Full remain quick presets.

The logo combines an upward folded mark with three measured telemetry bars. Release banners use actual app screenshots with no embedded version text. Color marks data or risk, not decoration; reduced motion disables transitions cleanly.
