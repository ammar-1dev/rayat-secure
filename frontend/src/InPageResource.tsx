import {boundedPreview} from './resourcePreview';
import { useEffect, useRef, useState, type ReactNode } from 'react';
import { createPortal } from 'react-dom';
import { X, Download, ExternalLink } from 'lucide-react';
import { download, request } from './api';
import { useDialogFocus } from './useDialogFocus';

/** Authenticated platform assets are previewed inside the active tab, never a new browser window. */
export function ResourceLink({ url, name, children }: { url: string; name: string; children?: ReactNode }) {
  const [open, setOpen] = useState(false);
  return <><button type="button" className="vg-resource-link" onClick={() => setOpen(true)}>{children || name}</button>{open && <ResourceDialog url={url} name={name} onClose={() => setOpen(false)}/>}</>;
}
export function ResourceDialog({ url, name, onClose, external = false }: { url: string; name: string; onClose: () => void; external?: boolean }) {
  const panel = useRef<HTMLDivElement>(null);
  const [media, setMedia] = useState<{ src: string; type: string; text?: string } | null>(null), [error, setError] = useState('');
  useDialogFocus(panel, onClose);
  useEffect(() => {
    if (external) return;
    setMedia(null);setError('');
    let src = '', live = true; const controller = new AbortController();
    if (!/^\/api\/assets\/[a-f0-9-]{36}\/content$/i.test(url)) { setError('هذا المورد غير متاح للمعاينة الداخلية.'); return; }
    request(url.slice(4), { signal: controller.signal, timeoutMs:60000 }).then(async response => {
      const type = (response.headers.get('content-type') || '').split(';')[0];
      if (!/^(image\/(png|jpeg|webp|gif)|video\/(mp4|webm)|audio\/|application\/pdf|text\/plain)/.test(type)) { await response.body?.cancel(); if (live) setMedia({ src: '', type }); return; }
      // Avoid buffering large films: same-origin media cookies are limited to this content endpoint.
      if (type.startsWith('video/') || type.startsWith('audio/')) { await response.body?.cancel(); if (live) setMedia({ src: url, type }); return; }
      const blob = await boundedPreview(response, type === 'text/plain' ? 512 * 1024 : 25 * 1024 * 1024);
      if (!blob) { if (live) setMedia({ src:'', type:'download' }); return; }
      const text = type === 'text/plain' ? await blob.text() : undefined;
      if (!live) return;
      src = URL.createObjectURL(blob); setMedia({ src, type, text });
    }).catch(e => { if (live && !controller.signal.aborted) setError(e.message); });
    return () => { live = false; controller.abort(); if (src) URL.revokeObjectURL(src); };
  }, [url, external]);
  return createPortal(<div className="vg-resource-overlay"><div ref={panel} className="vg-resource-dialog" role="dialog" aria-modal="true" aria-label={name} tabIndex={-1}><header><h2>{name}</h2><button className="icon" type="button" onClick={onClose} aria-label="إغلاق المعاينة"><X/></button></header>
    {external ? <><p className="vg-resource-notice">موقع خارجي. قد تمنع سياسته عرضه داخل المنصة؛ يمكنك عندها زيارته في النافذة نفسها. لن نفتح تبويبًا جديدًا.</p><iframe title={name} src={url} sandbox="allow-scripts allow-forms" referrerPolicy="no-referrer"/><a className="button secondary" href={url} target="_self" rel="noreferrer"><ExternalLink size={17}/> زيارة الموقع في النافذة نفسها</a></> : <>
      <div className="vg-resource-content">{error ? <p role="alert">{error}</p> : !media ? <p role="status">جارٍ تجهيز المعاينة…</p> : media.type.startsWith('image/') ? <img src={media.src} alt={name}/> : media.type.startsWith('video/') ? <video src={media.src} controls playsInline/> : media.type.startsWith('audio/') ? <audio src={media.src} controls/> : media.type === 'application/pdf' ? <iframe title={name} src={media.src}/> : media.text !== undefined ? <pre dir="auto">{media.text}</pre> : <p>هذه الصيغة أو هذا الحجم مخصص للتنزيل، وليست هناك معاينة داخلية آمنة له.</p>}</div>
      <button type="button" className="secondary" onClick={() => download(url.slice(4), name).catch(e => setError(e.message))}><Download size={17}/> تنزيل الملف</button></>}
  </div></div>, document.body);
}
