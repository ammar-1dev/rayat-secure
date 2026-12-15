import { SlideSkip } from './SlideSkip';
import { useEffect, useRef, useState, useSyncExternalStore } from 'react';
import { createPortal } from 'react-dom';
import { Play, RotateCcw } from 'lucide-react';
import { useAuth } from './ui';
import { request } from './api';
import { useCyber } from './cyber';
import { waitingStore } from './waiting';
import { BrandLoader } from './Waiting';
import { useDialogFocus } from './useDialogFocus';

export type WelcomeVideoSource = { key: string; title: string; url: string; durationSeconds: number; bytes: number; builtIn: boolean };
const defaultVideo: WelcomeVideoSource = { key: 'orbit', title: 'الترحيب المداري', url: '/brand/welcome-orbit-silent.mp4', durationSeconds: 20, bytes: 4527241, builtIn: true };

/** A login event opens one owner-selected film. Background waiting never unmounts it. */
export function WelcomePortal() {
  const { user, welcome, dismissWelcome } = useAuth();
  const waiting = useSyncExternalStore(waitingStore.subscribe, waitingStore.getSnapshot);
  const [visibleSerial, setVisibleSerial] = useState<number | null>(null);
  useEffect(() => {
    if (!user || !welcome) setVisibleSerial(null);
    else if (!waiting.length) setVisibleSerial(welcome.serial);
  }, [user?.id, welcome?.serial, waiting.length]);
  if (!user || !welcome || visibleSerial !== welcome.serial) return null;
  return createPortal(<WelcomeScreen key={welcome.serial} name={welcome.name} onClose={dismissWelcome}/>, document.body);
}

function WelcomeScreen({ name, onClose, source }: { name: string; onClose: () => void; source?: WelcomeVideoSource }) {
  const { theme, motion } = useCyber();
  const panel = useRef<HTMLDivElement>(null), video = useRef<HTMLVideoElement>(null);
  const [selected, setSelected] = useState<WelcomeVideoSource | null>(source || null);
  const [failed, setFailed] = useState(false), [blocked, setBlocked] = useState(false);
  const [buffering, setBuffering] = useState(true), [retry, setRetry] = useState(0);
  const [progress, setProgress] = useState(0);
  const [isMobile,setIsMobile]=useState(()=>typeof window!=='undefined'&&window.matchMedia('(max-width: 768px)').matches);
  useEffect(()=>{const query=window.matchMedia('(max-width: 768px)'),update=()=>setIsMobile(query.matches);update();query.addEventListener?.('change',update);return()=>query.removeEventListener?.('change',update)},[]);
  useDialogFocus(panel, onClose);

  useEffect(() => {
    if (source) { setSelected(source); return; }
    let live = true;
    const controller = new AbortController();
    // Only network failure selects the local fallback; no timer dismisses the welcome.
    const timer = setTimeout(() => controller.abort(), 5000);
    request('/auth/welcome', { signal: controller.signal, cache: 'no-store' }, false)
      .then(r => r.json())
      .then((s: WelcomeVideoSource) => {
        const safe = s && typeof s.key === 'string' && typeof s.url === 'string' &&
          (/^\/brand\/welcome-(orbit|kinetic)-silent\.mp4$/.test(s.url) || /^\/api\/auth\/welcome\/[a-f0-9-]{36}\/content$/.test(s.url));
        if (live) setSelected(safe ? s : defaultVideo);
      })
      .catch(() => { if (live) setSelected(defaultVideo); })
      .finally(() => clearTimeout(timer));
    return () => { live = false; clearTimeout(timer); controller.abort(); };
  }, [source]);

  useEffect(() => {
    const v = video.current;
    if (!v || !selected) return;
    let live = true;
    setFailed(false); setBlocked(false); setBuffering(true); setProgress(0);
    const onProgress = () => {
      try {
        const d = v.duration;
        if (!d || !isFinite(d)) return;
        let ahead = 0;
        for (let i = 0; i < v.buffered.length; i++) if (v.buffered.start(i) <= v.currentTime + 0.1) ahead = Math.max(ahead, v.buffered.end(i));
        setProgress(Math.min(100, Math.round((ahead / d) * 100)));
      } catch { /* صامت */ }
    };
    v.addEventListener('progress', onProgress);
    v.addEventListener('loadedmetadata', onProgress);
    v.addEventListener('canplay', onProgress);
    v.muted = true; v.defaultMuted = true; v.volume = 0;
    const silent = () => { if (!v.muted || v.volume !== 0) { v.muted = true; v.volume = 0; } };
    const play = () => {
      v.play()?.then(() => { if (live) { setBlocked(false); setBuffering(false); } }).catch((error: DOMException) => {
        if (!live || error.name === 'AbortError') return;
        setBuffering(false);
        if (v.error || error.name === 'NotSupportedError') setFailed(true);
        else if (v.paused) setBlocked(true);
      });
    };
    const resumeVisible = () => { if (document.visibilityState === 'visible' && v.paused && !v.ended && !v.error) play(); };
    v.addEventListener('volumechange', silent);
    document.addEventListener('visibilitychange', resumeVisible);
    // R4: autoplay the selected silent film even when decorative motion is reduced.
    play();
    return () => { live = false; v.removeEventListener('progress', onProgress); v.removeEventListener('loadedmetadata', onProgress); v.removeEventListener('canplay', onProgress); v.pause(); v.removeEventListener('volumechange', silent); document.removeEventListener('visibilitychange', resumeVisible); };
  }, [selected?.url, retry]);

  const retryVideo = () => { setFailed(false); setBlocked(false); setBuffering(true); setRetry(n => n + 1); };
  const startBlockedVideo = () => {
    const v = video.current;
    if (!v) return;
    v.muted = true; v.defaultMuted = true; v.volume = 0;
    v.play().then(() => { setBlocked(false); setBuffering(false); }).catch(() => { if (v.error) setFailed(true); });
  };
  return <div className="vg-welcome-overlay vg-welcome-fullscreen" data-theme={theme} dir="rtl">
    <div ref={panel} className="vg-welcome-dialog" role="dialog" aria-modal="true" aria-labelledby="welcome-title" aria-describedby="welcome-description" tabIndex={-1} data-motion={motion} data-video-key={selected?.key}>
      <h1 id="welcome-title" className="sr-only">أهلًا {name.split(' ')[0]} في RayatSecure</h1>
      <p id="welcome-description" className="sr-only">فيديو ترحيبي صامت يعمل تلقائيًا بملء الشاشة حتى نهايته أو التخطي. اسحب المقبض لليسار. بلوحة المفاتيح يمكنك التركيز على المقبض والضغط على Enter أو Space أو End، أو استخدام Escape.</p>
      <div className="vg-welcome-film">
        {!selected&&<img className="vg-welcome-poster" src="/intro-poster.jpg" alt="" aria-hidden="true"/>}
        {selected && <video key={selected.url + retry} ref={video} src={selected.url} poster={selected.url === "/brand/welcome-kinetic-silent.mp4" ? "/brand/poster-kinetic.jpg" : "/intro-poster.jpg"} autoPlay muted playsInline disablePictureInPicture disableRemotePlayback controlsList="nodownload noremoteplayback noplaybackrate" preload={isMobile ? 'metadata' : 'auto'} onEnded={onClose} onError={() => { setFailed(true); setBlocked(false); setBuffering(false); }} onCanPlay={() => setBuffering(false)} onPlaying={() => { setBlocked(false); setBuffering(false); }} onWaiting={() => setBuffering(true)} aria-label={selected.title + ' — فيديو صامت بملء الشاشة'}/>}
        {(!selected || buffering && !failed && !blocked) && (
          <div className="vg-welcome-loading" role="status" aria-live="polite" aria-label={'تجهيز فيديو الترحيب' + (progress ? ' — ' + progress + '%' : '')}>
            <BrandLoader />
            <div className="vg-welcome-progress" role="progressbar" aria-valuemin={0} aria-valuemax={100} aria-valuenow={progress} aria-label="نسبة تجهيز الفيديو">
              <i style={{ width: Math.max(4, progress) + '%' }} />
            </div>
            <span className="vg-welcome-hint">{progress > 0 ? 'اكتمل التحميل ' + progress + '%' : 'يبدأ التشغيل فورًا'}</span>
          </div>
        )}
        {failed && <div className="vg-welcome-problem" role="alert"><p>تعذّر تحميل الفيديو. يمكنك إعادة المحاولة أو سحب شريط التخطي.</p><button type="button" className="vg-welcome-retry" onClick={retryVideo}><RotateCcw size={18}/> إعادة المحاولة</button></div>}
        {blocked && !failed && <button type="button" className="vg-welcome-start" onClick={startBlockedVideo}><Play size={22}/> المتصفح منع التشغيل التلقائي — تشغيل الترحيبية</button>}
      </div>
      <SlideSkip onSkip={onClose}/>
    </div>
  </div>;
}

/** Owner previews use the same autoplay/slide-only interface without publishing the preview. */
export function WelcomePreview({ onClose, source }: { onClose: () => void; source?: WelcomeVideoSource }) {
  return createPortal(<WelcomeScreen name="بك" source={source} onClose={onClose}/>, document.body);
}
