import {test} from 'node:test';
import assert from 'node:assert/strict';
import {externalFieldBatches} from '../src/externalFieldBatches.ts';
test('splits full code fields without truncation and ignores unchanged values',()=>{
 const fields=Array.from({length:6},(_,i)=>({id:`f${i}`,maxLength:4000}));
 const old=Object.fromEntries(fields.map(f=>[f.id,'']));
 const draft=Object.fromEntries(fields.map((f,i)=>[f.id,i===0?'':String(i).repeat(4000)]));
 const batches=externalFieldBatches(fields,old,draft);
 assert.equal(batches.length,3);
 assert.deepEqual({...Object.assign({},...batches)},Object.fromEntries(Object.entries(draft).filter(([k])=>k!=='f0')));
 for(const batch of batches)assert.ok(Object.entries(batch).reduce((n,[k,v])=>n+k.length+v.length,0)<=8192);
});
test('rejects invalid lengths and NUL but permits the literal backslash-zero sequence',()=>{
 const fields=[{id:'code',maxLength:4000}];
 assert.equal(externalFieldBatches(fields,{code:''},{code:'\\0'})[0].code,'\\0');
 assert.throws(()=>externalFieldBatches(fields,{code:''},{code:'bad\0value'}));
 assert.throws(()=>externalFieldBatches(fields,{code:''},{code:'x'.repeat(4001)}));
 assert.deepEqual(externalFieldBatches(fields,{code:'same'},{code:'same'}),[]);
});
