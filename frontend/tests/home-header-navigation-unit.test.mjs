import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
const landing=readFileSync(new URL('../src/CyberLanding.tsx',import.meta.url),'utf8');
const css=readFileSync(new URL('../src/theme-parity.css',import.meta.url),'utf8');
test('primary home action opens labs, secondary action returns to home',()=>{
 assert.match(landing,/onClick=\{\(\) => navigate\('\/labs'\)\}>\s*الدخول للمختبرات/);
 assert.match(landing,/onClick=\{\(\) => navigate\(homeDestination\(user\?\.role\)\)\}>\s*العودة للرئيسية/);
});
test('light header matches dark-mode transparency and backdrop blur',()=>{
 assert.match(css,/background: transparent !important/);
 assert.match(css,/backdrop-filter: blur\(16px\)/);
});
