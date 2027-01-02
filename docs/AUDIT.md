# v1.5.0 release audit

Date: 3 January 2027 (updating the 28 November 2026 v1.4.0, 23 November 2026 v1.3.0, 19 November 2026 v1.2.0, 17 November 2026 v1.1.0, and 6 November 2026 v1.0.0 baselines).

## v1.5.0 Findings fixed

| Priority | Concrete failure | Fix and evidence |
|---|---|---|
| Critical | `tools/install-windows.ps1` blocked on `Start-Process ... --companion -Wait`, hanging `Install Antigravity Monitor.cmd` indefinitely after VSIX installation due to inherited console handles. | Launched the companion detached via `Start-ScheduledTask` (with non-`-Wait` WinExe fallback) and polled `http://127.0.0.1:4599/api/health` for version/build readiness while keeping `-NoNewWindow` in `tools/start-companion.ps1` to prevent Windows 11 Terminal flashes. Verified via `tests/mcp-app.test.ts`, `tests/platform.test.ts`, and a live 18s exit-code-`0` Windows installation. |
| High | Flagship Gemini models advertised `1,048,576` raw capacity while Antigravity auto-compacts around `485k–512k`, hiding imminent compaction; naive `Number(...)` config parsing risked coercing `null`/`""`/`false` to `0`. | Added `DEFAULT_COMPACTION_CEILING = 512_000`, `effectiveContextLimit()`, `rawCapacity`, `compactionCapped`, and configurable `compactionLimitTokens` (`0` = raw model window) with strict `typeof === 'number'` (`tools/state.mjs`) and empty-string (`media/dashboard.js`) guards. Verified across `tests/models.test.ts`, `tests/messages.test.ts`, `tests/state.test.ts`, and live `/api/snapshot` (`capacity=512000`, `rawCapacity=1048576`, `compactionCapped=True`). |
| High | Clicking **Dashboard** inside the inline composer card clicked `[data-testid="plugin-sidebar-mcp-app-item"]`, jumping away from the active conversation; global DOM fallbacks could match stray main-pane buttons; tray click did not open a fresh session with standby Monitor. | Removed `findSidebarPluginItem()`, excluded `[data-testid="sidebar-split"]` / `[data-testid="plugin-sidebar-sortable-item"]`, scoped `findPluginLauncherInSidePanel()` & `findBrowserCard()` strictly to `findAuxPanelRoot()`, and added `openNewSessionWithMonitor` wired to Windows tray click + primary menu item (`tools/cdp-badge.mjs`, `tools/monitor-server.mjs`, `tools/windows-launcher.cs`). Verified via VM execution in `tests/injector-target.test.ts`. |
| High | Historical daily usage buckets were repriced against wall-clock `Date.now()`, VSIX companion fallback could freeze or resurrect across stop/restart races, and MCP App state flushes could overwrite companion buckets/config keys. | Anchored `summariseUsage()` to each bucket's UTC date (`src/core/usage.ts`), added `companionGeneration` + active-request cancellation + 2-miss unfreeze in `src/app/extension.ts`, and added `mergeStateBuckets()` + `mergeStateConfig()` in `tools/mcp-app-server.mjs`. |
| Medium | Untrusted conversation titles with `\r`/`\n` or `$(codicon)` tokens could break IDE Markdown tables or inject icons; weekly quota countdown lacked a `Number.isFinite` guard; `color-mix(in srgb, ...)` broke `rgba?` luminance detection in Chromium. | Hardened `escapeMarkdown()` with newline collapse + CommonMark-safe `\\$(` escape (`src/core/presentation.ts`), added finite weekly reset guards (`src/app/statusbar.ts`), added `color(srgb ...)` parsing in `syncCardSurfaceTone()` (`tools/cdp-badge.mjs`, `VERSION = 34`), clipped `DrawBreakdownBar` in `tools/windows-flyout.cs`, and added DPI scaling + bounce-guarded auto-dismiss + Pin/Copy actions. |
| Medium | **284 / 284** automated tests pass (`npm test`), Windows launcher checks (`scripts/check-windows-launchers.ps1`) pass at `v1.5.0`, `npm audit` reports 0 vulnerabilities, and `release/v1.5.0/` archives + `SHA256SUMS.txt` are verified. | — |

## v1.4.0 Findings fixed

| Priority | Concrete failure | Fix and evidence |
|---|---|---|
| High | Fresh launches of Antigravity Desktop 2.34+ omit CLI `--csrf_token` and updater restarts (`--updated`) dropped live DevTools, leaving plugin/companion panes stuck on `Authorization needed` (plus a `ReferenceError: host is not defined` crash in `dashboard.js`). | Packaged Antigravity Monitor as a native Antigravity Plugin (`plugin/`) with `SessionStart` + `PreInvocation` token hooks (`tools/plugin-session-hook.mjs` -> `POST /api/token` + `shouldReauthCompanion()`), fixed `host` binding and primary **Relaunch Antigravity** action in `media/dashboard.js`, and added boot-safe one-shot recovery (`shouldAutoRelaunchAppProcess()` + `requireRunning: true`) in `tools/monitor-server.mjs`. Verified via `tests/mcp-app.test.ts`, `tests/platform.test.ts`, and live plugin discovery. |
| High | Antigravity IDE (`9223`) ran its composer in a loopback `extensionView` `iframe` without CLI `--csrf_token`; `isAttachableTarget` skipped `iframe` targets, IDE VSIX lacked a companion bridge, and the badge stacked below the model picker. | Allowed strictly loopback `http:`/`https:` `iframe` attachment + `9223` fallback in `tools/cdp-badge.mjs` (`VERSION = 32`), anchored `.agy-composer-footer` immediately left of Send, added `projectCompanionSnapshot()` + `127.0.0.1:4599` bridge in `src/app/extension.ts`, and updated `editor` `unauthorized` copy. Verified live against `Antigravity IDE.exe` (`attached: 2`, `hub:http:53430` reachable). |
| Medium | Removing Antigravity Monitor or toggling Windows boot startup required manual Registry/task cleanup, tray flyout height left dead bottom space, `state.json` grew unbounded, and `impeccable detect` flagged halo animations and sub-12px text. | Added `Antigravity Monitor_Uninstaller.exe` + checkable tray **Start on Boot**, dynamic `DesiredHeight()` flyout sizing (`tools/windows-flyout.cs`), 120-day bucket retention (`tools/state.mjs`), serialized `commandChain` MCP calls (`tools/mcp-app-bridge.ts`), and `dashboard.css`/`dashboard.js` cleanups (`impeccable detect --json` -> `[]`). |
| Medium | **254 / 254** automated tests pass (`npm test`), Windows launcher checks (`scripts/check-windows-launchers.ps1`) pass, and `release/v1.4.0/` archives + `SHA256SUMS.txt` are verified. | — |

## v1.3.0 Findings fixed

| Priority | Concrete failure | Fix and evidence |
|---|---|---|
| High | Sign-in entries started PowerShell with `-WindowStyle Hidden`; Windows Terminal kept a console window open, the companion ran inside it, and closing it stopped the companion, so Antigravity was not recognized after sign-in. The logon task's last result was `0xC000013A`, the console-close exit code. | Startup shortcut, Run entry, and logon task run `Antigravity Monitor.exe --companion`, which starts the script with `CreateNoWindow`. The companion inherits that hidden console. Verified by a scratch-port run (start, reuse, supervised exit code 1 after stop, EXE-launched start) and by wiring tests in `tests/platform.test.ts`. The sign-in window was not observed on a desktop. |
| Medium | Startup failures were invisible once the console was hidden. | Failures append to `companion-error.log`; verified by forcing a missing `package.json` (exit 1, message logged). |
| Medium | A 6-second readiness window and a port race reported false failures when another launcher started first. | Readiness waits 20 seconds; a launcher that loses the port race adopts the running instance. |
| High | Antigravity 2.34 hides the request token; the monitor dropped the running backend before probing it, so it reported Standby while Antigravity ran. | Token-less candidates are kept; a 401 yields `unauthorized`; the dashboard and status bar say "Authorization needed". Verified against live Antigravity 2.34.0. |
| High | A 401 from one scheme was discarded when the other scheme failed to connect. | `dedupeBackends` ranks a refused-but-answering candidate first. Test in `tests/monitor-auth.test.ts`. |
| High | The DevTools badge attached to any DevTools target, including workers and other debuggees on the same port. | `isAttachableTarget` accepts page targets only. Test in `tests/injector-target.test.ts`. |
| Medium | Discovery notes never reached a stable snapshot, and a refused poll reported "No Antigravity backend answered". | Notes are part of the snapshot signature; refused polls report the token problem. |

The v1.2.0 audit below remains the record of earlier conditions.
 Scope: local monitoring for desktop Antigravity, Antigravity IDE, VS Code, and VS Code Insiders, covering forward-compatible backend schemas, quota-pool disambiguation, catalog slug humanization, DevTools attachment (`VERSION = 24`), `data-terminal` UI/motion updates, and universal installer packaging.

## v1.2.0 Findings fixed

| Priority | Concrete failure | Fix and evidence |
|---|---|---|
| High | Hardcoded Argon group matching failed to distinguish sibling pools or future pools when reset percentages tied (e.g. `Claude and GPT models` vs `Gemini 4 Argon` both at 100% weekly). | Replaced hardcoded matching in `resolveQuotaGroup` (`src/core/quota.ts`) with pool description membership parsing, distinctive dedicated-pool token matching, family-aware tie-breaking, generic family fallback, and window aliases, synced via `snapshot.activeQuotaGroupId`; unit and live checks pass (`24/24` picker models resolved). |
| High | Newer backend model entries omitting `displayName` or introducing slugs (such as `M532..M535` `Gemini 4 Neon`, `M537`, `M578` `Gemini 4 Hydrogen Sonar`) risked unresolved IDs or missing pricing estimates. | Added `FALLBACK_MODELS`, `humanizeSlug` in `buildCatalog`, expanded `parseUserStatus` field aliases (`modelOrAlias.alias`, `record.modelId`, `maxContextTokens`), name-based pricing fallback, raised model row cap (`24` -> `64`), and `Promise.allSettled` retry backoff (`10s`); unit and live checks pass. |
| High | Missing `DevToolsActivePort` left desktop users with an invisible badge and zero dashboard diagnostic; reloading/normal Start Menu icons dropped `--remote-debugging-port=9222`; ZIP headers kept `\` separators; and in-page upgrades leaked listeners and orphaned the `MutationObserver`. | Exposed `badge` status + 1-click **Relaunch Antigravity with badge** (`relaunchApp`) in `/api/snapshot` & Overview notice, probed `127.0.0.1:9222` fallback, added semantic `PROBE`/`placePill` ancestor fallback (`VERSION = 24`), replaced `MutationObserver` & added `AbortController` cleanup, added top-level Start Menu `"Antigravity (with Monitor)"` shortcut & upgrade cleanup, and normalized ZIP headers to `/`; unit & archive checks pass. |
| Medium | Future Antigravity backend updates (new step response types, alternate token field names, bare `RUNNING`/`IDLE` statuses, renamed language-server binaries) could silently drop telemetry or discovery. | Updated `src/core/analysis.ts`, `src/core/select.ts`, `src/core/discovery.ts`, `src/app/monitor.ts`, and `tools/cdp-badge.mjs` (`Code - Insiders` support); unit regression tests pass. |
| Low | Launcher build/check scripts hardcoded `v1.1.0` strings, `release/v1.1.0` mixed unpacked staging dirs at top level, and dead quota helpers (`parseQuotaRows`, `sanitiseLimits`, `devtoolsPortFiles`) remained in `tools/`. | Parameterized `scripts/build-windows-launchers.ps1` and `scripts/check-windows-launchers.ps1`, organized unpacked dirs under `staging/`, and removed unused legacy helpers (~90 lines). |

## v1.1.0 Findings fixed

| Priority | Concrete failure | Fix and evidence |
|---|---|---|
| High | Early returns in `pollInstance` (e.g. `new-thread`) skipped updating `previousStepCounts`, and running peers omitted daily `recordUsageDelta`. | Wrapped selection in `try ... finally` to always sync `previousStepCounts` after parsing trajectories and recorded running peer deltas; regression test passes. |
| High | Waiting in standby with zero discovered backends surfaced `error` when discovery returned empty with no prior focus. | `deriveStatus` returns `disconnected` (`Standby`) on discovery standby; regression test passes. |
| High | New backend models (including `Gemini 4 Argon` and new model variants) fell back ambiguously or lacked quota-pool isolation across multi-group Gemini responses. | Auto-merged live picker models into catalog, correlated pools via `description` and `resetTime` hints, separated Argon pricing/pool from `Gemini Models`; unit and live backend tests pass. |
| Medium | Switching backends or pinning/unpinning a conversation triggered full `refreshNow()`, wiping `analysisCache` across threads and re-running discovery. | `selectBackend` and `pinConversation` now re-publish immediately and `schedule(0)` while preserving cached analysis; regression test passes. |
| Medium | Polling an instance could read all uncached idle peer trajectories in one burst on discovery. | Bounded peer warmup to running peers plus at most one uncached idle peer per cycle. |
| Medium | Companion dashboard `POST /api/command` waited up to 1.5s for the next polling interval; inline badge lost custom/essentials density when switching threads; extension warnings checked only `modelId`. | Added immediate `pull()` on command resolution, preserved `prior.density` on conversation switch (`VERSION = 21`), and resolved `selectedModelId ?? modelId` in `maybeWarnAboutQuota`. |
| Medium | Running-companion installer preflight hit `/api/snapshot` during startup before `latest` populated, risking false timeout failure, and PowerShell 5.1 failed `$PSScriptRoot` inside `param(...)`. | Updated `tools/install-windows.ps1` preflight check to validate `/api/health` (`service === 'antigravity-monitor'`) and resolved `$PackageRoot` in script body. |
| Medium | Background CDP loop sent extra `__agmTakeRefresh` / `__agmTakeSettings` evaluations and unconditional `push()` calls when only reading state. | Consolidated `__agmDrain()` into one round-trip, gated `checkRefresh` pushes on `contextKey` / `modelName` changes, rejected `CdpConnection.ready` immediately on premature socket close, and added `window.__agmOwner` guards on global listeners. |
| Low | Dead formatting/model/badge helpers (`clamp`, `formatWeekday`, `hasPricedModel`, `QUOTA_ROWS`, `agedLimit`, `parseReset`, `formatReset`, `sessionLimit`, `preference`, `remember`) added dead code across modules. | Removed unused helpers across `src/core/values.ts`, `src/core/format.ts`, `src/core/models.ts`, and `tools/cdp-badge.mjs`. |

## v1.0.0 Findings fixed

| Priority | Concrete failure | Fix and evidence |
|---|---|---|
| High | A slow full-trajectory read blocked subsequent summary cycles for healthy apps. | Detached analysis lifetime; regression executes repeated summary cycles while a trajectory remains pending. |
| High | Canceled, stopped, or replaced-backend work could restore obsolete results. | Abort and identity checks reject late analysis, discovery, and account completion. Cancellation and removal regressions pass. |
| Medium | An inactive model consumed its low-quota warning before becoming active. | Only the active model disarms its warning; recovery rearms it. Activation resets warning state. |
| Medium | Raising the response limit left the same oversized conversation cached as unreadable. | A changed payload limit invalidates analysis and aborts reads using the old limit. |
| Medium | A directory media request or malformed URL could throw in the companion request handler. | Explicit asset allowlist, guarded reads, and guarded URL parsing. A real process remains healthy after invalid requests. |
| Medium | Local HTTP and RPC boundaries were weaker than the documented local-only behavior. | Host, Origin, JSON type, message values, and both RPC transport destinations are checked. CSP nonces use cryptographic random bytes. |
| Medium | Native usage writes could truncate a previous JSON file or clear dirty state across an asynchronous write race. | Synchronous temporary-file replacement. A forced rename failure preserves the previous valid file and remains retryable. |
| Medium | POSIX discovery missed spaced macOS paths, misattributed hosts, or skipped socket fallback after empty `lsof` output. | Parent-chain ownership, explicit executable names, defensive TSV parsing, and `ss` fallback. The generated shell executes successfully against controlled fixtures. |
| Medium | Normal macOS supervised update could fail after `bootout` had already terminated the recorded PID. | Exited PIDs are accepted; loaded jobs are unloaded with checked errors before replacement. Ownership checks include user and expected script path. |
| Medium | An occupied POSIX port with an unreadable health response could pass installation preflight. | TCP occupancy is checked separately; unrecognized listeners block changes before startup or runtime writes. |
| Medium | Following a model switch, the badge's remembered quota status could suppress the local expiry transition of a new cached reading. | Every rendered snippet records its actual quota state. Browser regression seeds the prior unavailable state and confirms a 25-second-old reading expires six seconds later. |
| Medium | The locked development glob matcher had a known denial-of-service advisory. | Pin the patched matcher through an override. The resulting locked tree reports zero known advisories in the recorded npm audit. |

## Validation

- TypeScript compilation, `esbuild` bundling (`media/mcp-app-bridge.js`), and **284 automated tests passed**, with no skips or failures (`npm test`).
- Contrast check (`antislop-human/contrast-check.py`): all **16** dark and light pairs PASS WCAG AA (minimum ratio `4.96:1`, `--muted` upgraded to `7.13:1` dark / `7.50:1` light), and live UI audit (`impeccable detect --json "http://127.0.0.1:4599"`) returned `[]` (**0** errors, **0** warnings).
- Live backend verification (`http://127.0.0.1:4599/api/snapshot`) verified live `Antigravity.exe` telemetry with `512,000` compaction ceiling (`rawCapacity=1,048,576`, `compactionCapped=True`, `badge=attached(1)`).
- Windows launcher build and check scripts verified embedded icons, `v1.5.0` product metadata, DPI/bounce-guard/compaction parsing, launch targets, and missing-file guards (`scripts/check-windows-launchers.ps1`).
- Local Windows installation (`tools/install-windows.ps1`) completed cleanly in 18s (exit code `0`, zero console hang), installing the Antigravity Plugin, Antigravity IDE VSIX, VS Code VSIX, scheduled task, and companion; `v1.5.0` archives, VSIX contents, normalized `/` ZIP headers, POSIX `0100755` bits, and `SHA256SUMS.txt` were verified after packaging.
- The isolated companion process test covers hostile Host, cross-origin and non-JSON commands, malformed URLs, invalid assets, and custom preferences retained after a real process restart. It uses temporary platform-specific data paths.
- Atomic-write failure preserves the prior JSON. Loopback RPC rejection is verified for HTTP and HTTPS before credentials are sent.
- Browser checks cover all four dashboard tabs, keyboard navigation, six snippet choices, immediate preview, saved acknowledgements, empty-choice fallback, model and route switches, and expiry without new snapshots.
- Actual installed companion pages were checked at 1440, 1024, 768, and 390 pixels. All four tabs fit without horizontal overflow. The live white-app card and customization controls were captured directly from its DevTools connection; no fixture snapshots were substituted in release images.
- The generated POSIX script passed shell syntax and controlled execution checks under Git Bash, including macOS ancestry, spaced paths, empty-`lsof` fallback, exact PID matching, and backend target parsing.
- All included platform tools passed JavaScript syntax checks. Startup document tests cover platform paths, XML escaping, spaces, and Linux field codes.
- Focused independent source reviews covered monitor cancellation, warning state, payload-limit retry, installer safety, and final HTTP/layout changes. No remaining blocker was identified in that reviewed scope.
- The dependency audit reported **zero known vulnerabilities** after the patched build-tool dependency was installed. This is a registry observation, not proof that all code is free of vulnerabilities.

## Release boundaries

No audit can establish the absence of all bugs. This result is evidence for the stated cases and environment.

Native macOS/Linux installation, login startup, app attachment, update, and uninstall have not run on those operating systems. Their implementations, fixture tests, shell execution, and source reviews are included; native acceptance remains pending. The prepared CI workflow also has not run remotely before upload.

Native editor activation after an editor restart were not repeated in this pass; installed version checks and activation/status tests cover their wiring. The white desktop app (`attached: 1`, `probedPages: 5`) and standalone companion (`http://127.0.0.1:4599`, **Relaunch Antigravity with badge** inline confirmation flow) were verified live. Screen readers, high-contrast themes, multiple windows behind one shared backend, and prolonged soak/load testing remain open.

Quotas are polled rather than pushed. Backend support, latency, and retries affect freshness. Installers preserve persisted state and backups, but forced process replacement can lose a few seconds of unflushed telemetry. Same-user hostile software is outside the companion's isolation boundary.

## Verdict

The confirmed release blockers found in this pass are fixed and covered by focused checks. Windows upload files are prepared; native macOS/Linux acceptance must remain explicit in release documentation.
