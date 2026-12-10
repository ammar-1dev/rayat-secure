// Read-only burst, NOT an exam workload or proof of production capacity.
// Only run against a server you own. Example: node scripts/load-readonly.mjs http://localhost:5080 100 1000
import {performance} from 'node:perf_hooks';
const base=process.argv[2]||'http://127.0.0.1:5080',concurrency=Math.max(1,Math.min(300,Number(process.argv[3]||100))),requests=Math.max(1,Math.min(10000,Number(process.argv[4]||1000)));
const times=[];let index=0,errors=0;const start=performance.now();
await Promise.all(Array.from({length:concurrency},async()=>{while(index++<requests){const t=performance.now();try{const r=await fetch(base+'/api/labs',{signal:AbortSignal.timeout(30000)});await r.text();if(!r.ok)errors++;}catch{errors++;}times.push(performance.now()-t);}}));
times.sort((a,b)=>a-b);const seconds=(performance.now()-start)/1000;
console.log(JSON.stringify({scenario:'public catalog only; no login, writes, media, TLS or real client network',concurrency,requests:times.length,errors,durationSeconds:+seconds.toFixed(2),requestsPerSecond:+(times.length/seconds).toFixed(2),medianMs:+times[Math.floor(times.length*.5)].toFixed(2),p95Ms:+times[Math.min(times.length-1,Math.floor(times.length*.95))].toFixed(2)},null,2));if(errors)process.exitCode=1;
