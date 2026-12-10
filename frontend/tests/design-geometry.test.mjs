import {test} from 'node:test';
import assert from 'node:assert/strict';
import {shapePaths,reorderIds,reconcileOrder,finiteCount} from '../src/geometry.ts';
for(const kind of ['wing','shell','lens','lens-long','ticket']){
 for(const [w,h] of [[160,116],[320,350],[440,520],[670,250],[1240,740],[260,145]]){
  test(`${kind} / ${w}×${h}: finite closed surface and partial open edge`,()=>{
   const p=shapePaths(kind,w,h);assert.equal(p.width,w);assert.equal(p.height,h);
   assert.ok(p.body.startsWith('M'));assert.ok(p.body.endsWith('Z'));assert.ok(p.edge.startsWith('M'));assert.ok(!p.edge.endsWith('Z'));
   assert.ok(!/NaN|Infinity|undefined/.test(p.body+p.edge));
  });
 }
}
test('reorder keeps every ID exactly once; does not mutate input',()=>{const ids=['a','b','c','d'];assert.deepEqual(reorderIds(ids,'a','c'),['b','c','a','d']);assert.deepEqual(ids,['a','b','c','d']);assert.deepEqual(reorderIds(ids,'d','a'),['d','a','b','c']);});
test('unknown or same reorder target is a no-op',()=>{const ids=['a','b'];assert.strictEqual(reorderIds(ids,'missing','b'),ids);assert.strictEqual(reorderIds(ids,'a','a'),ids);});
test('new paths append, removed paths disappear, duplicate saved IDs collapse',()=>{assert.deepEqual(reconcileOrder(['c','c','missing','a'],['a','b','c','d']),['c','a','b','d']);assert.deepEqual(reconcileOrder([],[]),[]);});
test('invalid dimensions cannot create corrupt SVG geometry',()=>{for(const k of ['wing','shell','lens','lens-long','ticket']){const p=shapePaths(k,NaN,Infinity);assert.ok(!/NaN|Infinity/.test(p.body+p.edge));assert.ok(p.width>=40&&p.height>=30)}});
test('real data counts reject non-numbers, negatives and infinities',()=>{assert.equal(finiteCount(NaN),0);assert.equal(finiteCount(Infinity),0);assert.equal(finiteCount(-5),0);assert.equal(finiteCount('40'),0);assert.equal(finiteCount(0),0);assert.equal(finiteCount(4.5),4.5);});
