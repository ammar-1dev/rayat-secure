import {test} from 'node:test';
import assert from 'node:assert/strict';
import {lockInert,lockBodyScroll} from '../src/interactionLocks.ts';
test('overlapping layers preserve and release inert in any order',()=>{
 for(const order of [[0,1],[1,0]]) {const el={inert:false};const releases=[lockInert(el),lockInert(el)];assert.equal(el.inert,true);releases[order[0]]();assert.equal(el.inert,true);releases[order[0]]();assert.equal(el.inert,true);releases[order[1]]();assert.equal(el.inert,false)}
 const el={inert:true};const release=lockInert(el);release();assert.equal(el.inert,true);
});
test('body scrolling stays locked until every layer releases',()=>{
 globalThis.document={body:{style:{overflow:'auto'}}};const a=lockBodyScroll(),b=lockBodyScroll();a();assert.equal(document.body.style.overflow,'hidden');a();b();assert.equal(document.body.style.overflow,'auto');delete globalThis.document;
});
