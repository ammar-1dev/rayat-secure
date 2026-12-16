/** Explain the actual failure without presenting a gateway error as a session violation. */
export function pageSessionAlert(message:string, code:string, status:number){
  const displayCode=code || (status ? String(status) : 'CONNECTION_UNAVAILABLE');
  if(status>=500 || /^5\d\d$/.test(code)) return {
    title:'الخدمة غير متاحة مؤقتًا',
    message:'تعذر على الخادم الاستجابة حاليًا. انتظر قليلًا ثم أعد المحاولة. إذا استمرت المشكلة، تواصل مع مسؤول المنصة.',
    code:displayCode,
  };
  if(code==='PAGE_ALREADY_ACTIVE'||code==='PAGE_LEASE_REQUIRED'||code==='ACCOUNT_ALREADY_ACTIVE') return {
    title:'الصفحة مستخدمة في نافذة أخرى',
    message:'أغلق النافذة الأخرى، ثم أعد المحاولة. إذا أُغلقت فجأة فقد تحتاج إلى الانتظار حتى 90 ثانية.',
    code:displayCode,
  };
  if(status===0 || code==='REQUEST_TIMEOUT') return {
    title:'تعذر الاتصال بالمنصة',
    message:'تحقق من اتصال الإنترنت ثم أعد المحاولة. إذا استمرت المشكلة، فقد تكون الخدمة غير متاحة مؤقتًا.',
    code:displayCode,
  };
  return {title:'تعذر تفعيل هذه الصفحة',message:message||'أعد المحاولة، وإن استمرت المشكلة فتواصل مع مسؤول المنصة.',code:displayCode};
}
