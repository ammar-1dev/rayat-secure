import React from 'react';import {createRoot} from 'react-dom/client';import {AttemptResult} from '../../src/Experience';
const allowed=new URLSearchParams(location.search).get('allowed')!=='false';
createRoot(document.getElementById('root')!).render(<AttemptResult attempt={{id:'a',number:1,percentage:50,passed:false,awardedPoints:5,labFinished:true,runPoints:5}} passPercentage={70} maximumPoints={10} labMaximum={10} allowAnswerReview={allowed} onContinue={()=>{}}/>);
