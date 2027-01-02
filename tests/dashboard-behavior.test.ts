import assert from 'node:assert/strict';
import * as fs from 'node:fs';
import * as path from 'node:path';
import { test } from 'node:test';

const ROOT = path.resolve(__dirname, '..', '..');
const dashboardJs = fs.readFileSync(path.join(ROOT, 'media', 'dashboard.js'), 'utf8');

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
