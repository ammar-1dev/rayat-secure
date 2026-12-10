import { useEffect, useRef, useState } from 'react';
import { Film, Upload, Play, Trash2, Check, Save } from 'lucide-react';
import { api, ApiError, uploadAsset, checkVideoPlayable } from './api';
import { useData, useToast, ErrorBox, Loading, Modal } from './ui';
import { useUnsaved } from './InterfaceSafety';
import { WelcomePreview, type WelcomeVideoSource } from './Welcome';

type WelcomeBank = { activeKey: string; revision: number; maxUploads: number; maxBytes: number; videos: WelcomeVideoSource[] };
export function WelcomeVideoManager() {
  const q = useData<WelcomeBank>('/manage/studio/welcome');
  const [selected, setSelected] = useState(''), [busy, setBusy] = useState(false), [error, setError] = useState('');
  const [preview, setPreview] = useState<WelcomeVideoSource | null>(null), [deleting, setDeleting] = useState<WelcomeVideoSource | null>(null);
  const [upload, setUpload] = useState<{percent:number;checking:boolean}|null>(null);
  const controller = useRef<AbortController | null>(null), toast = useToast();
  useUnsaved(!!q.data && !!selected && selected !== q.data.activeKey || !!upload, 'اختيار فيديو الترحيب أو رفعه');
  useEffect(() => () => controller.current?.abort(), []);
  useEffect(() => { if(q.data&&Array.isArray(q.data.videos))setSelected(key=>q.data!.videos.some(v=>v.key===key)?key:q.data!.activeKey); }, [q.data]);
  if(q.loading&&!q.data)return <Loading/>;
  if(q.error)return <ErrorBox text={q.error} retry={q.reload}/>;
  const bank=q.data;if(!bank)return null;
  const uploaded=(Array.isArray(bank.videos)?bank.videos:[]).filter(v=>!v.builtIn).length;
  const save=async()=>{if(busy||!selected)return;setBusy(true);setError('');try{await api('/manage/studio/welcome','PUT',{key:selected,revision:bank.revision});q.setData({...bank,activeKey:selected,revision:bank.revision+1});q.reload();toast('تم حفظ اختيار فيديو الترحيب للجميع.')}catch(e){setError((e as Error).message);if(e instanceof ApiError&&e.code==='WELCOME_CONFLICT'){setSelected('');q.reload()}}finally{setBusy(false)}};
  return <section className="vg-welcome-manager studio-panel" id="welcome-videos" aria-labelledby="welcome-settings-title">
    <div className="vg-welcome-settings-head"><span className="eyebrow">بعد كل تسجيل دخول ناجح</span><h2 id="welcome-settings-title"><Film size={23}/> فيديو واحد تختاره. خلفية تغطي الشاشة.</h2><p>ارفع فيديوهاتك، واختر واحدًا، ثم احفظ الاختيار. يعرض صامتًا، دون إطار أو هوامش مشغّل. يبقى حتى نهايته أو سحب شريط التخطي.</p></div>
    <p className="vg-welcome-settings-note">العرض بنمط ملء المساحة: قد تُقص أطراف الفيديو عند اختلاف نسبة الشاشة، دون تمديد الصورة أو تشويهها. عاينه على الهاتف والحاسوب، وضع النص المهم في الوسط. هذا ملء لمساحة صفحة المتصفح؛ شريط المتصفح يتحكم به المتصفح نفسه.</p>
    <fieldset disabled={busy} className="vg-welcome-video-choices"><legend>الفيديو المعروض لجميع المستخدمين</legend><div className="vg-welcome-video-list">{(Array.isArray(bank.videos)?bank.videos:[]).map((v:any)=><article className={'vg-welcome-video-item '+(selected===v.key?'selected':'')} key={v.key}>
      <label><input type="radio" name="welcome-video" value={v.key} checked={selected===v.key} onChange={()=>setSelected(v.key)}/><span><strong>{v.title}</strong><small>{v.builtIn?'فيديو مرفق':'فيديو مرفوع'} · {Math.round(v.durationSeconds)} ثانية · {(v.bytes/1024/1024).toFixed(1)} MB</small></span></label>
      {bank.activeKey===v.key&&<span className="vg-welcome-active"><Check size={14}/> المعروض حاليًا</span>}
      <div className="actions"><button type="button" onClick={()=>setPreview(v)} aria-label={'معاينة '+v.title}><Play size={16}/> معاينة</button>{!v.builtIn&&<button type="button" className="danger-text" disabled={busy||bank.activeKey===v.key} title={bank.activeKey===v.key?'احفظ اختيار فيديو آخر قبل حذف النشط':'حذف الفيديو غير النشط'} aria-label={'حذف '+v.title} onClick={()=>setDeleting(v)}><Trash2 size={16}/> حذف</button>}</div>
    </article>)}</div></fieldset>
    <div className="vg-welcome-upload-row"><label className={'vg-welcome-upload '+(busy||uploaded>=bank.maxUploads?'disabled':'')}><Upload size={20}/><span>{busy?'جارٍ تنفيذ العملية…':'إضافة فيديو إلى مكتبة الترحيب'}</span><input aria-label="إضافة فيديو ترحيبي" type="file" accept=".mp4,.webm,video/mp4,video/webm" disabled={busy||uploaded>=bank.maxUploads} onChange={async e=>{
      const input=e.currentTarget,file=input.files?.[0];input.value='';if(!file||busy)return;
      if(!/\.(mp4|webm)$/i.test(file.name)){setError('اختر MP4 أو WebM. يفضّل MP4 بترميز H.264.');return}
      if(!file.size||file.size>bank.maxBytes){setError('الفيديو يجب أن يكون أكبر من صفر وحتى 256 MB.');return}
      const abort=new AbortController();controller.current=abort;setBusy(true);setError('');setUpload({percent:0,checking:true});
      try{await checkVideoPlayable(file,abort.signal);if(abort.signal.aborted)throw new Error('أُلغي تجهيز الفيديو.');setUpload({percent:0,checking:false});const added=await uploadAsset(file,'WelcomeVideo',undefined,{localProgress:true,signal:abort.signal,onProgress:percent=>setUpload({percent,checking:percent===100})});setSelected(added.id);q.reload();toast('أُضيف الفيديو إلى المكتبة. اضغط حفظ اختيار الترحيب لنشره.');}
      catch(e){setError((e as Error).message);q.reload();}
      finally{setUpload(null);setBusy(false);controller.current=null;}
    }}/></label><small>MP4 / WebM · حتى 256 MB · {uploaded} من {bank.maxUploads} فيديو. مقطع H.264 قصير وخفيف أفضل للاتصال المحدود.</small></div>
    {upload&&<div className="vg-upload-progress" aria-live="polite"><label htmlFor="welcome-upload-progress">{upload.checking?(upload.percent===100?'اكتمل النقل؛ يتحقق الخادم من الملف…':'فحص إمكانية التشغيل محليًا…'):'نقل الفيديو: '+upload.percent+'%'}</label><progress id="welcome-upload-progress" max={100} value={upload.percent}/><button type="button" className="secondary" onClick={()=>controller.current?.abort()}>إلغاء الرفع</button></div>}
    <p className="vg-welcome-settings-note">رفع الملف وحده لا ينشره. النشط فقط مادة ترحيب عامة؛ لا تضع بيانات حساسة فيه. يُفحص تشغيله في متصفحك قبل الرفع، لكن ذلك ليس تحويل ترميز تلقائيًا ولا فحص برمجيات ضارة. يبدأ الترحيب تلقائيًا حتى مع تقليل المؤثرات الزخرفية، دون زر إيقاف أو زر تخطٍّ منفصل. شريط السحب يدعم لوحة المفاتيح أيضًا.</p>
    {error&&<ErrorBox text={error}/>}
    <div className="vg-welcome-save-row"><button type="button" className="primary" disabled={busy||!selected||selected===bank.activeKey} onClick={save}><Save size={18}/> حفظ اختيار الترحيب</button><small>{selected!==bank.activeKey?'اختيار جديد غير محفوظ.':'الاختيار محفوظ للجميع.'}</small></div>
    {preview&&<WelcomePreview source={preview} onClose={()=>setPreview(null)}/>}
    {deleting&&<Modal title="حذف فيديو غير نشط" onClose={()=>{if(!busy)setDeleting(null)}}><p>حذف «{deleting.title}» من مكتبة الترحيب نهائيًا؟ لا يمكن حذف النشط أو الفيلمين المرفقين.</p><div className="actions"><button type="button" className="danger" disabled={busy} onClick={async()=>{setBusy(true);setError('');try{await api('/assets/'+deleting.key,'DELETE');if(selected===deleting.key)setSelected(bank.activeKey);setDeleting(null);q.reload();toast('تم حذف الفيديو غير النشط.')}catch(e){setError((e as Error).message)}finally{setBusy(false)}}}>تأكيد الحذف</button><button type="button" disabled={busy} onClick={()=>setDeleting(null)}>إلغاء</button></div></Modal>}
  </section>;
}
