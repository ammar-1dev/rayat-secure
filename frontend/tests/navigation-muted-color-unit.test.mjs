import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { dirname, join } from 'node:path';

const here = dirname(fileURLToPath(import.meta.url));
const css = readFileSync(join(here, '..', 'src', 'assessment-layout.css'), 'utf8');

test('primary navigation links, Paths button, and active/hover states share the muted token', () => {
  assert.match(css, /\.vg-primary-nav > \.header-nav-item,[\s\S]*?color: var\(--vg-muted\) !important/);
  assert.match(css, /header-nav-item:hover:not\(\.active\):not\(\[aria-current="page"\]\)/);
  assert.match(css, /\.header-nav-item:is\(\.active, \[aria-current="page"\]\) \{\s*color: var\(--vg-muted\) !important/);
  assert.match(css, /\.header-nav-item svg \{\s*color: currentColor !important/);
});
