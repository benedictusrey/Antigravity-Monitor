import assert from 'node:assert/strict';
import * as fs from 'node:fs';
import * as path from 'node:path';
import { test } from 'node:test';

const ROOT = path.resolve(__dirname, '..', '..');
const dashboardJs = fs.readFileSync(path.join(ROOT, 'media', 'dashboard.js'), 'utf8');
const dashboardCss = fs.readFileSync(path.join(ROOT, 'media', 'dashboard.css'), 'utf8');

test('dashboard ticks live timestamps in place without calling full renderActivePane every second', () => {
  assert.doesNotMatch(dashboardJs, /setInterval\([\s\S]{0,120}renderActivePane\(\)[\s\S]{0,40}1000\)/);
  assert.match(dashboardJs, /data-countdown-iso/);
  assert.match(dashboardJs, /data-age-iso/);
});

test('dashboard detects VS Code / Antigravity IDE light theme classes in resolvedTheme', () => {
  assert.match(dashboardJs, /vscode-light/);
});

test('dashboard surfaces context headroom turns remaining, segmented displayMode, and slash-key thread search', () => {
  assert.match(dashboardJs, /estimatedTurnsLeft/);
  assert.match(dashboardJs, /avgDeltaPerTurn/);
  assert.match(dashboardJs, /event\.key === '\/'/);
  assert.match(dashboardJs, /type:\s*'segmented'/);
});

test('dashboard CSS defines specular optical tokens, AA muted contrast, headroom pill, and narrow mcp-app pane polish', () => {
  assert.match(dashboardCss, /--specular:/);
  assert.match(dashboardCss, /--well-shadow:/);
  assert.match(dashboardCss, /#9aa3b5/);
  assert.match(dashboardCss, /#4b5568/);
  assert.match(dashboardCss, /\.headroom-pill\s*\{/);
  assert.match(dashboardCss, /body\[data-host="mcp-app"\]/);
  assert.match(dashboardCss, /prefers-reduced-motion:\s*reduce/);
});

test('dashboard surfaces 512k compaction ceiling, 999+ turns, compactionLimitTokens setting, and contentEditable/search keyboard guards', () => {
  assert.match(dashboardJs, /compactionCapped/);
  assert.match(dashboardJs, /compactionLimitTokens/);
  assert.match(dashboardJs, /999\+/);
  assert.match(dashboardJs, /isContentEditable/);
  assert.match(dashboardJs, /forceShowSearch/);
  assert.match(dashboardJs, /String\(input\.value\)\.trim\(\) === ''/);
});

test('dashboard CSS defines concentric radii, hero radial studio glow, and compaction ceiling badge', () => {
  assert.match(dashboardCss, /--radius:\s*10px/);
  assert.match(dashboardCss, /--hero-glow:/);
  assert.match(dashboardCss, /\.ceiling-tag\s*\{/);
});
