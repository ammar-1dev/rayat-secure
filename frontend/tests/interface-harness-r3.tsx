// Test-only Vite entry. Not referenced by the production index or included in the production build.
import React,{useState} from 'react';
import{createRoot}from'react-dom/client';
import * as api from '../src/api';
import{waitingStore}from'../src/waiting';
import{WaitingOverlay}from'../src/Waiting';
import{ResourceDialog}from'../src/InPageResource';
import{InterfaceBoundary}from'../src/InterfaceSafety';
import '../src/styles.css';import '../src/formal.css';import '../src/refinements.css';
if(!import.meta.env.DEV)throw Error('This isolated harness is not a production application entry.');
function Fault(){throw Error('Private injected fault detail must never be displayed');return null;}
function Harness(){
 const[resource,setResource]=useState<{url:string;name:string}|null>(null),[fault,setFault]=useState(false);
 Object.assign(window,{r3Qa:{...api,waitingStore,openResource:(url:string,name='مورد اختبار')=>setResource({url,name}),injectFault:()=>setFault(true)}});
 return <><main className="app dark" id="harness-main" tabIndex={-1}><h1>بيئة اختبار معزولة</h1><button id="resource-trigger" onClick={()=>{}}>مرجع التركيز</button><InterfaceBoundary onReset={()=>setFault(false)}>{fault?<Fault/>:<p id="healthy">القسم يعمل</p>}</InterfaceBoundary></main>{resource&&<ResourceDialog {...resource} onClose={()=>setResource(null)}/>}<WaitingOverlay/></>;
}
createRoot(document.getElementById('root')!).render(<Harness/>);
