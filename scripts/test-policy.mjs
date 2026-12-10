// TEST SERVERS ONLY. Never publish these fictional operator details on a real installation.
export async function ensureTestPolicy(base,token){
 let response=await fetch(base+'/api/policy'),p=await response.json();
 if(!p.published){response=await fetch(base+'/api/policy',{method:'PUT',headers:{Authorization:'Bearer '+token,'Content-Type':'application/json','X-CyberLabs':'1'},body:JSON.stringify({...p,operator:'مشغل اختبار معزول',country:'بيئة اختبار',contact:'test-only@example.invalid',published:true})});if(!response.ok)throw new Error('Could not prepare isolated TEST policy');p=await response.json();}
 return p;
}
