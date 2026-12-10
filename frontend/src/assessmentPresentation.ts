// Presentation only: the server remains the authority for holds, deadlines and grading.
export type MonitoringNotice = {held?: boolean; decision?: string};
export function assessmentHoldNotice(m: MonitoringNotice | null | undefined) {
 if (!m?.held) return null;
 return m.decision === 'Denied'
  ? {title:'تم حظر المتابعة بقرار المراقب',detail:'رُفض الاستكمال؛ وقت الاختبار مستمر.',denied:true}
  : {title:'تم حظر المتابعة مؤقتًا',detail:'بانتظار موافقة المراقب؛ وقت الاختبار مستمر.',denied:false};
}
export function questionFooterAction(index:number,count:number):'next'|'submit'|'none' {
 if (!Number.isInteger(index)||!Number.isInteger(count)||count<1||index<0||index>=count) return 'none';
 return index===count-1?'submit':'next';
}
