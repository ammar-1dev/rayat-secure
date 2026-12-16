import {test} from 'node:test';
import assert from 'node:assert/strict';
import ts from 'typescript';
import {readFileSync} from 'node:fs';
const source=readFileSync(new URL('../src/pageSessionAlert.ts',import.meta.url),'utf8');
const js=ts.transpile(source,{module:ts.ModuleKind.ES2022,target:ts.ScriptTarget.ES2022});
const {pageSessionAlert}=await import('data:text/javascript;base64,'+Buffer.from(js).toString('base64'));
test('502 is described as service unavailability, not a page lease',()=>{
 const a=pageSessionAlert('Application failed to respond','502',502);
 assert.equal(a.code,'502');assert.match(a.title,/الخدمة غير متاحة/);assert.doesNotMatch(a.message,/90 ثانية/);
});
test('connection failure and timeout get network guidance',()=>{
 assert.match(pageSessionAlert('Failed to fetch','',0).title,/الاتصال/);
 assert.match(pageSessionAlert('timeout','REQUEST_TIMEOUT',0).message,/الإنترنت/);
});
test('active page conflict gets the 90 second guidance',()=>{
 const a=pageSessionAlert('active','PAGE_ALREADY_ACTIVE',409);
 assert.match(a.message,/90 ثانية/);assert.equal(a.code,'PAGE_ALREADY_ACTIVE');
});
test('other errors preserve the server message without incorrectly claiming 403',()=>{
 const a=pageSessionAlert('رسالة الخادم','BROWSER_MISMATCH',401);
 assert.equal(a.message,'رسالة الخادم');assert.equal(a.code,'BROWSER_MISMATCH');
});
