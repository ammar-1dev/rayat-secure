import { ShieldCheck, Compass, Timer, EyeOff, Ban, ClipboardX, Hourglass } from 'lucide-react';

/**
 * 17.4.52 — وضع التقييم.
 * الخادم يعرّف المراقبة بثلاثة أعلام: restricted / splitView / blockClipboard + minutes.
 * فنجعلها خيارًا واحدًا واضحًا:
 *   اختبار مراقب  = restricted + blockClipboard + splitView + مدة إلزامية
 *   محاكاة حرة    = إيقاف الأعلام الثلاثة + مدة غير مفروضة
 */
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

const FEATURES: Record<AssessmentMode, { icon: typeof Timer; text: string }[]> = {
  exam: [
    { icon: Timer, text: 'مؤقت إلزامي لا يتوقف' },
    { icon: Ban, text: 'رصد الخروج من النافذة ومغادرة التبويب' },
    { icon: ClipboardX, text: 'تعطيل النسخ واللصق' },
    { icon: ShieldCheck, text: 'يتطلب إكمال كل الأسئلة قبل التسليم' },
  ],
  simulation: [
    { icon: Compass, text: 'استكشاف حر للبيئة دون قيود' },
    { icon: EyeOff, text: 'لا رصد ولا اعتماد متصفح' },
    { icon: ClipboardX, text: 'النسخ واللصق متاحان' },
    { icon: Hourglass, text: 'الخروج في أي وقت دون عقوبة' },
  ],
};

export function AssessmentModeToggle({
  test,
  onChange,
  disabled,
  showMinutesHint,
}: {
  test: any;
  onChange: (patch: Record<string, any>) => void;
  disabled?: boolean;
  showMinutesHint?: boolean;
}) {
  const mode = modeOf(test);
  const set = (m: AssessmentMode) => {
    const patch: Record<string, any> = {};
    if (m === 'exam') {
      patch.restricted = true;
      patch.blockClipboard = true;
      patch.splitView = true;
    } else {
      patch.restricted = false;
      patch.blockClipboard = false;
      patch.splitView = false;
    }
    onChange(patch);
  };

  return (
    <div className="amode" role="radiogroup" aria-label="وضع التقييم">
      <div className="amode-switch">
        <button
          type="button"
          role="radio"
          aria-checked={mode === 'exam'}
          className={'amode-opt' + (mode === 'exam' ? ' is-on exam' : '')}
          disabled={disabled}
          onClick={() => set('exam')}
        >
          <ShieldCheck size={16} aria-hidden="true" />
          وضع الاختبار
        </button>
        <button
          type="button"
          role="radio"
          aria-checked={mode === 'simulation'}
          className={'amode-opt' + (mode === 'simulation' ? ' is-on sim' : '')}
          disabled={disabled}
          onClick={() => set('simulation')}
        >
          <Compass size={16} aria-hidden="true" />
          وضع المحاكاة الحرة
        </button>
      </div>
      <ul className={'amode-features ' + mode}>
        {FEATURES[mode].map(({ icon: I, text }) => (
          <li key={text}>
            <I size={13} aria-hidden="true" />
            {text}
          </li>
        ))}
      </ul>
      {mode === 'simulation' && showMinutesHint && (
        <small className="amode-hint">
          المدة أعلاه تصبح تقديرية فقط — لا مؤقت يُلزم الطالب في وضع المحاكاة.
        </small>
      )}
    </div>
  );
}

/** شارة تُعرض داخل المختبر للطالب لتعكس الوضع. */
export function AssessmentModeBadge({ mode }: { mode: AssessmentMode }) {
  return mode === 'exam' ? (
    <span className="amode-badge exam" title="جلسة مراقبة: المؤقت يعمل والنسخ معطّل">
      <ShieldCheck size={11} aria-hidden="true" /> جلسة مراقبة
    </span>
  ) : (
    <span className="amode-badge sim" title="محاكاة حرة: بلا مؤقت أو رصد">
      <Compass size={11} aria-hidden="true" /> محاكاة حرة
    </span>
  );
}
