import { CheckCircle2, ArrowLeft, Lock, ListChecks } from 'lucide-react';

export type FinishGate = {
  /** هل يمكن الضغط الآن؟ */
  ready: boolean;
  /** عدد المهام المكتملة من الإجمالي — يظهر في السبب */
  done: number;
  total: number;
  /** سبب إضافي اختياري (مثل: «بانتظار تسليم الاختبار») */
  reason?: string;
  /** هل هذا الخزر «إنهاء المختبر» أم «الدرس التالي»؟ */
  final?: boolean;
};

/**
 * 17.4.52 — زر الانتقال/الإنهاء بلا تعطيل صامت.
 * - معطّل ⇒ opacity 0.5 + cursor not-allowed + سطر سبب ظاهر دائمًا + tooltip عند الهوفر/التركيز.
 * - جاهز ⇒ توهج سماوي ونبض خفيف عندما يكون «إنهاء المختبر».
 * لا نستخدم disabled الحقيقي حتى يبقى التركيز متاحًا لقارئ الشاشة ويتيح التلميح.
 */
export function FinishAction({
  gate,
  busy,
  onClick,
}: {
  gate: FinishGate;
  busy?: boolean;
  onClick: () => void;
}) {
  const { ready, done, total, reason, final } = gate;
  const pct = total > 0 ? Math.round((done / total) * 100) : 100;
  const blockers: string[] = [];
  if (done < total) blockers.push(`يجب إكمال جميع المهام أولاً (${done}/${total})`);
  if (reason) blockers.push(reason);
  const explain = blockers.join(' · ') || '';
  const label = final ? 'إنهاء المختبر' : 'الدرس التالي';

  return (
    <div className={'finish-action' + (ready ? ' is-ready' : ' is-gated') + (final ? ' is-final' : '')}>
      <div className="finish-wrap">
        <button
          type="button"
          className={'lx-next-btn finish-btn' + (ready && final ? ' is-glow' : '')}
          aria-disabled={!ready || !!busy}
          aria-describedby={!ready ? 'finish-reason' : undefined}
          aria-busy={busy || undefined}
          onClick={() => {
            if (ready && !busy) onClick();
          }}
        >
          {ready ? (
            final ? (
              <CheckCircle2 size={18} aria-hidden="true" />
            ) : (
              <ArrowLeft size={19} aria-hidden="true" />
            )
          ) : (
            <Lock size={16} aria-hidden="true" />
          )}
          <span>{busy ? 'جارٍ التحقق…' : label}</span>
          {ready && !final && <ArrowLeft size={19} aria-hidden="true" />}
        </button>
        {!ready && (
          <span className="finish-tip" role="tooltip">
            <ListChecks size={13} aria-hidden="true" />
            {explain}
          </span>
        )}
      </div>
      {!ready && (
        <p className="finish-reason" id="finish-reason" role="status">
          <ListChecks size={14} aria-hidden="true" />
          <span>{explain}</span>
          {total > 0 && (
            <span className="finish-progress" aria-hidden="true">
              <i style={{ width: pct + '%' }} />
            </span>
          )}
        </p>
      )}
    </div>
  );
}
