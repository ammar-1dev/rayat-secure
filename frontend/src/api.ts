import { withWaiting, needsWaiting, waitingLabel } from './waiting';
import {rememberRetry,retryUntil} from './retryBudget';
const previousTab = (() => { try { return sessionStorage.getItem('rayat_page_token'); } catch { return null; } })();
export const tabToken = previousTab?.length === 64 ? previousTab : Array.from(crypto.getRandomValues(new Uint8Array(32)), x => x.toString(16).padStart(2, '0')).join('');
try { sessionStorage.setItem('rayat_page_token', tabToken); } catch { /* Retain this page's token in memory. */ }
const inFlight = new Map<string, Promise<any>>();
let token = '', refreshPromise: Promise<any> | null = null;
export class ApiError extends Error {
  constructor(message: string, public status = 0, public code = '', public traceId = '',public retryAt=0) { super(message); }
}
export function setToken(value: string) { token = value; }
export async function refresh() {
  if (!refreshPromise) {
    // The lock queue and the complete response body both have a deadline.
    const signal = AbortSignal.timeout(20000);
    const perform = async () => {
      const response = await fetch('/api/auth/refresh', { method: 'POST', credentials: 'same-origin', signal, headers: { 'X-CyberLabs': '1' } });
      const value = await response.json();
      if (!response.ok) throw new ApiError(value.message || 'انتهت الجلسة', response.status, value.code);
      token = value.accessToken; return value;
    };
    refreshPromise = (navigator.locks ? navigator.locks.request('cyberlabs-refresh', { signal }, perform) : perform()).finally(() => { refreshPromise = null; });
  }
  return refreshPromise;
}
export type RequestOptions = RequestInit & { timeoutMs?: number };
/* 17.4.60 — سياق المحاكاة التفاعلية مهلة قصيرة مقصودة.
   كان كل نداء داخلها يساوي MELE 60s: أمر في طرفية معلّقة يُبقى «busy» (دوّار + إدخال
   مقفل) دقيقة كاملة قبل أي رسالة — يبدو كتجمّد أبدي. 10s هو ما يطلبه المستخدم
   ويترك وقتًا كافيًا لعمليات الخادم الحقيقية (بث دائم للـheartbeat والموضع). */
const SIM_DEADLINE_MS = 10000;
export { SIM_DEADLINE_MS };
const deadlineMs=(path:string)=>
  /^\/simulations\//.test(path) ? SIM_DEADLINE_MS :
  (/\/(chunk|content|download)(?:\?|$)|\/uploads\/[^/]+\/complete(?:\?|$)|^\/assets\/upload(?:\?|$)/.test(path)?600000:60000);
/** The signal remains connected after headers arrive: consuming text/blob is covered too. */
export async function request(path: string, init: RequestOptions = {}, retry = true): Promise<Response> {
  const blocked=retryUntil(path);if(blocked>Date.now())throw new ApiError("انتظر انتهاء العداد قبل إعادة المحاولة.",429,"RETRY_PENDING","",blocked);
  const { timeoutMs = deadlineMs(path), ...fetchInit } = init;
  const deadline = AbortSignal.timeout(timeoutMs);
  const signal = init.signal ? AbortSignal.any([init.signal, deadline]) : deadline;
  let response: Response;
  try {
    response = await fetch('/api' + path, { ...fetchInit, credentials: 'same-origin', signal, headers: { 'X-CyberLabs': '1', 'X-RayatSecure-Tab': tabToken, ...(token ? { Authorization: 'Bearer ' + token } : {}), ...init.headers } });
  } catch (error) {
    if (deadline.aborted && !init.signal?.aborted) throw new ApiError('انتهت مهلة الاتصال. قد يكون الخادم نفّذ العملية؛ تحقق من حالتها قبل إعادة إرسالها.', 0, 'REQUEST_TIMEOUT');
    throw error;
  }
  // A rejected authorization request did not execute the action; renew once only.
  if (response.status === 401 && retry && !path.startsWith('/auth')) {
    await response.body?.cancel();
    try { await refresh(); } catch {
      token = ''; window.dispatchEvent(new Event('session-expired'));
      throw new ApiError('انتهت الجلسة. سجّل الدخول مجددًا.', 401);
    }
    signal.throwIfAborted(); return request(path, init, false);
  }
  if (!response.ok) {
    let value: any = {};
    try { value = await response.json(); } catch (error) { if (signal.aborted) throw error; }
    const retryAt=rememberRetry(path,value,response.headers.get('Retry-After'));
    throw new ApiError(value.message || 'تعذر إكمال الطلب.', response.status, value.code, value.traceId,retryAt);
  }
  return response;
}
export function api<T = any>(path: string, method = 'GET', body?: unknown, options: { signal?: AbortSignal; timeoutMs?: number } = {}): Promise<T> {
  const serialized = body === undefined ? undefined : JSON.stringify(body), visible = needsWaiting(path, method), key = JSON.stringify([method, path, serialized]);
  if (visible && inFlight.has(key)) return inFlight.get(key)!;
  let arrived = 0;
  const perform = async () => {
    const deadline = AbortSignal.timeout(options.timeoutMs ?? deadlineMs(path));
    const signal = options.signal ? AbortSignal.any([options.signal, deadline]) : deadline;
    try {
      const response = await request(path, { method, signal, timeoutMs: options.timeoutMs, headers: { 'Content-Type': 'application/json' }, body: serialized });
      const text = await response.text(); arrived = performance.now();
      return (text ? JSON.parse(text) : null) as T;
    } catch (error) {
      if (deadline.aborted && !options.signal?.aborted) throw new ApiError('انتهت مهلة الاتصال. تحقق من نتيجة العملية قبل إعادة إرسالها.', 0, 'REQUEST_TIMEOUT');
      throw error;
    }
  };
  if (!visible) return perform();
  const pending = withWaiting(waitingLabel(path), perform).then((value: any) => {
    // Preserve the server timestamp; carry only actual presentation time for the exam clock.
    if (value && typeof value === 'object' && value.serverTime) value._displayDelayMs = performance.now() - arrived;
    return value as T;
  }).finally(() => inFlight.delete(key));
  inFlight.set(key, pending); return pending;
}
export type UploadOptions = { onProgress?: (percent: number) => void; signal?: AbortSignal; localProgress?: boolean; simulationPackageId?: string };
export async function uploadAsset(file: File, purpose: string, labId?: string, options: UploadOptions = {}) {
  const query = new URLSearchParams({ purpose, name: file.name }); if (labId) query.set('labId', labId); if (options.simulationPackageId) query.set('simulationPackageId', options.simulationPackageId);
  const upload = () => new Promise<any>((resolve, reject) => {
    const xhr = new XMLHttpRequest(); xhr.open('POST', '/api/assets/upload?' + query); xhr.withCredentials = true; xhr.timeout = 600000;
    xhr.setRequestHeader('Content-Type', 'application/octet-stream'); xhr.setRequestHeader('X-CyberLabs', '1'); xhr.setRequestHeader('X-RayatSecure-Tab', tabToken); if (token) xhr.setRequestHeader('Authorization', 'Bearer ' + token);
    const abort = () => xhr.abort(), clean = () => options.signal?.removeEventListener('abort', abort);
    xhr.upload.onprogress = event => { if (event.lengthComputable) options.onProgress?.(Math.round(event.loaded / event.total * 100)); };
    xhr.onload = () => { clean(); let value: any = {}; try { value = JSON.parse(xhr.responseText || 'null'); } catch { /* Keep the safe fallback. */ } if (xhr.status >= 200 && xhr.status < 300) resolve(value); else {const retryAt=rememberRetry('/assets/upload',value||{},xhr.getResponseHeader?.('Retry-After')??null);reject(new ApiError(value?.message || 'تعذّر رفع الملف.', xhr.status, value?.code, value?.traceId,retryAt));} };
    xhr.onerror = () => { clean(); reject(new ApiError('انقطع الاتصال أثناء الرفع. تحقق من المكتبة قبل إعادة رفع الملف.')); };
    xhr.ontimeout = () => { clean(); reject(new ApiError('انتهت مهلة الرفع. تحقق من المكتبة قبل إعادة المحاولة.', 0, 'REQUEST_TIMEOUT')); };
    xhr.onabort = () => { clean(); reject(new ApiError('أُلغي الرفع من هذا الجهاز. تحقق من المكتبة؛ ربما اكتمل الطلب لدى الخادم.', 0, 'UPLOAD_ABORTED')); };
    if (options.signal?.aborted) { reject(new ApiError('أُلغي الرفع.', 0, 'UPLOAD_ABORTED')); return; }
    options.signal?.addEventListener('abort', abort, { once: true }); xhr.send(file);
  });
  const execute=async()=>{
    try { return await upload(); }
    catch(error) {
      // Only a confirmed authorization rejection is safe to repeat. Never retry an uncertain write.
      if (!(error instanceof ApiError) || error.status!==401) throw error;
      const check=()=>{if(options.signal?.aborted)throw new ApiError('أُلغي الرفع.',0,'UPLOAD_ABORTED');};check();
      try { await refresh(); } catch { token='';window.dispatchEvent(new Event('session-expired'));throw new ApiError('انتهت الجلسة. سجّل الدخول مجددًا قبل الرفع.',401); }
      check();options.onProgress?.(0);return upload();
    }
  };
  return options.localProgress ? execute() : withWaiting('جارٍ رفع الملف والتحقق من صيغته', execute);
}
/** Decode a frame locally; no file data is sent until this resolves. */
export function checkVideoPlayable(file: File, signal?: AbortSignal): Promise<void> {
  return new Promise((resolve, reject) => {
    const video = document.createElement('video'), url = URL.createObjectURL(file); let settled = false;
    const finish = (error?: string) => { if (settled) return; settled = true; clearTimeout(timer); signal?.removeEventListener('abort', abort); video.onloadeddata = null; video.onerror = null; video.pause(); video.removeAttribute('src'); video.load(); URL.revokeObjectURL(url); error ? reject(new Error(error)) : resolve(); };
    const abort = () => finish('أُلغي تجهيز الفيديو.');
    const timer = setTimeout(() => finish('تعذّر التحقق من تشغيل الفيديو. جرّب MP4 بترميز H.264 ومقطعًا أقصر.'), 15000);
    if (signal?.aborted) { abort(); return; }
    signal?.addEventListener('abort', abort, { once: true });
    video.muted = true; video.preload = 'auto'; video.playsInline = true; video.onloadeddata = () => finish(); video.onerror = () => finish('هذا المتصفح لا يستطيع تشغيل ترميز الفيديو. حوّله إلى MP4 / H.264 ثم أعد المحاولة.'); video.src = url; video.load();
  });
}
export async function download(path: string, name: string, method = 'GET') {
  return withWaiting('جارٍ تنزيل ملفك', async () => {
    try {
      const response = await request(path, { method, timeoutMs: 600000 }), url = URL.createObjectURL(await response.blob());
      const link = document.createElement('a'); link.href = url; link.download = name; link.click(); setTimeout(() => URL.revokeObjectURL(url), 1000);
    } catch (error) {
      if (error instanceof DOMException && error.name === 'TimeoutError') throw new ApiError('انتهت مهلة التنزيل. تحقق من اتصالك ثم اطلب الملف مجددًا.', 0, 'REQUEST_TIMEOUT');
      throw error;
    }
  });
}
