import { defineConfig } from '@playwright/test';
export default defineConfig({
  testDir:'./tests',testMatch:['design2026.spec.ts','refinements2026.spec.ts','interface-r3.spec.ts','refinements-r4.spec.ts'],workers:1,fullyParallel:false,retries:0,
  timeout:90000,expect:{timeout:15000},
  use:{baseURL:process.env.CYBERLABS_TEST_URL||'http://127.0.0.1:5080',viewport:{width:1440,height:900},headless:true,actionTimeout:15000,navigationTimeout:30000,trace:'retain-on-failure'},
  outputDir:process.env.RayatSecure_TEST_OUTPUT||'../docs/test-results/design2026-artifacts',
  reporter:[['list'],['json',{outputFile:process.env.RayatSecure_TEST_REPORT||'../docs/test-results/design2026-results.json'}]],
});
