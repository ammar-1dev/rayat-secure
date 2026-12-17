import { ShieldCheck, Compass } from 'lucide-react';

export type AssessmentMode = 'exam' | 'simulation';

export function modeOf(test: any): AssessmentMode {
  return test?.restricted ? 'exam' : 'simulation';
}

export function applyMode(test: any, mode: AssessmentMode) {
  if (mode === 'exam') {
    test.restricted = true;
    test.blockClipboard = true;
    test.splitView = true;
  } else {
    test.restricted = false;
    test.blockClipboard = false;
    test.splitView = false;
  }
}

export function AssessmentModeToggle({test,onChange,disabled}: {test:any;onChange:(patch:Record<string,any>)=>void;disabled?:boolean;showMinutesHint?:boolean}) {
  const choices=[
    {key:'restricted',label:'رصد مغادرة التبويب واعتماد المتصفح'},
    {key:'timed',label:'تفعيل المؤقت الإلزامي'},
    {key:'requireAllAnswers',label:'اشتراط الإجابة عن كل الأسئلة قبل التسليم'},
    {key:'blockClipboard',label:'تعطيل النسخ واللصق'},
    {key:'splitView',label:'عرض السؤال والخيارات بالتناوب'},
  ];
  return <div className="amode" role="group" aria-label="خيارات حماية الاختبار">{choices.map(({key,label})=><label className="check" key={key}><input type="checkbox" checked={key==='timed'?(test?.timed??!!(test?.restricted||test?.bindBrowser)):!!test?.[key]} disabled={disabled} onChange={e=>onChange(key==='restricted'&&test?.timed==null?{[key]:e.target.checked,timed:!!(test?.restricted||test?.bindBrowser)}:{[key]:e.target.checked})}/>{label}</label>)}</div>;
}

/** شارة تُعرض داخل المختبر للطالب لتعكس الوضع. */
export function AssessmentModeBadge({ mode }: { mode: AssessmentMode }) {
  return mode === 'exam' ? (
    <span className="amode-badge exam" title="جلسة مراقبة: رصد مغادرة التبويب">
      <ShieldCheck size={11} aria-hidden="true" /> جلسة مراقبة
    </span>
  ) : (
    <span className="amode-badge sim" title="لا يُرصد مغادرة التبويب">
      <Compass size={11} aria-hidden="true" /> محاكاة حرة
    </span>
  );
}
