// Isolated development-only test entry: never imported by index.html or a production route.
import React from 'react';
import {createRoot} from 'react-dom/client';
import {AuthProvider,useAuth} from '../src/ui';
import {CyberProvider} from '../src/cyber';
import {WelcomePortal} from '../src/Welcome';
import {WaitingOverlay} from '../src/Waiting';
import {withWaiting,waitingStore} from '../src/waiting';
import '../src/styles.css';import '../src/formal.css';import '../src/refinements.css';
if(!import.meta.env.DEV)throw Error('The welcome harness is a development-only entry.');
function Harness(){
 const {loading,login,logout}=useAuth();
 Object.assign(window,{r4Qa:{ready:!loading,login,logout,waitingStore,beginWait:()=>{
  let finish!:()=>void;const pending=new Promise<void>(resolve=>{finish=resolve;});
  // A controlled test promise, not a production delay or an endpoint.
  Object.assign(window,{r4FinishWait:finish});void withWaiting('انتظار اصطناعي لفحص الاستمرارية',()=>pending);
 }}});
 return <><main className="app" id="main-content" tabIndex={-1}><h1>فحص استمرارية الترحيب المعزول</h1><button id="focus-reference">مرجع التركيز</button></main><WaitingOverlay/><WelcomePortal/></>;
}
createRoot(document.getElementById('root')!).render(<CyberProvider><AuthProvider><Harness/></AuthProvider></CyberProvider>);
