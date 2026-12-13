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

/**
 * 17.4.59 — هل يظهر زر «تسليم الاختبار» في التذييل الآن؟
 * السياسة: زر التسليم حاضر دائمًا (مع تأكيد) بدل أن يختفي من الأسئلة الوسطى
 * ويظهر فجأة في الأخير. في السؤال الأخير يبقى زر «التالي» معطّلًا بوضوح.
 * «التالي» يظهر فقط إذا وُجد سؤال تالٍ حقيقي — لا زر ميت.
 */
export function examFooterActions(index: number, count: number): { next: boolean; submit: boolean } {
  const valid = Number.isInteger(index) && Number.isInteger(count) && count > 0 && index >= 0 && index < count;
  if (!valid) return { next: false, submit: false };
  return { next: index < count - 1, submit: true };
}
