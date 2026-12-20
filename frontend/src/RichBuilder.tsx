import {TaskTypeSelector} from "./CatalogTasks";
import {TaskConfiguration,VariantFlagEditor} from "./ManagedTasks";
import {SimulationActivityEditor,PracticalSectionEditor} from "./SimulationEditor";
import {SimulationLauncher} from "./SimulationWorkspace";
import {defaultSimulation,defaultTrainingSimulation} from "./simulation";
import {
  FocusBlock,
  FocusEditor,
  isFocus,
  focusKinds,
  focusDefaults,
} from "./FocusBlocks";
import { ClarificationEditor } from "./Experience";
import { RichEditor, RichText } from "./RichText";
import { DualLanguageFields, BilingualText, ContentLanguageScope, ContentLanguageButton, type ContentLang } from "./Bilingual";
import { contentText, sectionHasTranslation } from "./lessonLayout";
import { AssetImage } from "./AssetPicker";
import "./studio.css";
import { CheckpointEditor } from "./CheckpointEditor";
import { SectionBudget } from "./PointBudget";
import { useState } from "react";
import { Upload, Plus, Trash2, Video, Image, FileText } from "lucide-react";
import { api, uploadAsset, ApiError } from "./api";
import { useAction, useData, Field, ErrorBox, Modal, Badge } from "./ui";
export function AssetPicker({
  purpose,
  labId,
  value,
  onSelect,
}: {
  purpose: string;
  labId?: string;
  value?: string;
  onSelect: (a: any) => void;
}) {
  const [page, setPage] = useState(1),
    q = useData(
      "/assets?purpose=" +
        purpose +
        "&page=" +
        page +
        (labId ? "&labId=" + labId : ""),
    ),
    { busy, run } = useAction(),
    [err, setErr] = useState("");
  return (
    <div className="asset-picker">
      <label className="upload-label">
        <Upload size={17} />
        {busy ? "جارٍ الرفع ومعالجة الملف…" : "رفع ملف"}
        <input
          type="file"
          disabled={busy}
          accept={
            purpose === "Video"
              ? ".mp4,.m4v,.mov,.webm"
              : purpose === "TaskZip"
                ? ".zip"
                : purpose === "TaskTemplate"
                  ? ".txt"
                  : ".jpg,.jpeg,.jfif,.png,.webp,.gif,.bmp,.tif,.tiff,.ico,.heic,.heif,.avif,.svg"
          }
          onChange={(e) => {
            const f = e.target.files?.[0];
            e.target.value = "";
            if (f)
              run(async () => {
                setErr("");
                try {
                  const a = await uploadAsset(f, purpose, labId);
                  onSelect(a);
                  q.reload();
                } catch (e) {
                  setErr(
                    (e as Error).message +
                      (e instanceof ApiError
                        ? " · " +
                          e.code +
                          (e.traceId ? " · مرجع " + e.traceId : "")
                        : ""),
                  );
                  throw e;
                }
              });
          }}
        />
      </label>
      <small>
        {purpose === "Video"
          ? "MP4 / M4V / MOV / WebM حتى 256MB وساعتين. يُنصح بترميز H.264 في MP4."
          : purpose === "TaskZip"
            ? "ZIP فقط حتى 256MB؛ يُحفظ كما هو دون فك الضغط. SHA-256 يُحسب تلقائيًا."
            : purpose === "TaskTemplate"
              ? "TXT UTF-8 حتى 1MB"
              : "JPG، PNG، WebP، GIF، BMP، TIFF، ICO، HEIC/HEIF، AVIF، SVG البسيط — حتى 20MB؛ SVG حتى 1MB. تُحوّل الصورة إلى WebP ثابتة (أول إطار/صفحة)."}{" "}
        لا يعتمد الرفع على برنامج مكافحة فيروسات؛ يتم التحقق من الصيغة داخل
        المنصة.
      </small>
      {err && <ErrorBox text={err} />}
      <select
        aria-label="ملف مرفوع سابقًا"
        value={value || ""}
        onChange={(e) => {
          const a = q.data?.items.find((x: any) => x.id === e.target.value);
          if (a) onSelect(a);
        }}
      >
        <option value="">اختر ملفًا مرفوعًا</option>
        {value && !q.data?.items.some((a: any) => a.id === value) && (
          <option value={value}>الملف المرفق الحالي</option>
        )}
        {q.data?.items.map((a: any) => (
          <option key={a.id} value={a.id}>
            {a.name} · {(a.bytes / 1024).toFixed(0)} KB
          </option>
        ))}
      </select>
      {q.error && <ErrorBox text={q.error} />}
      <div className="actions">
        <button
          type="button"
          disabled={page <= 1}
          onClick={() => setPage(page - 1)}
        >
          السابق
        </button>
        <small>{page}</small>
        <button
          type="button"
          disabled={page * 30 >= (q.data?.total || 0)}
          onClick={() => setPage(page + 1)}
        >
          التالي
        </button>
      </div>
    </div>
  );
}
export function RichSectionEditor({
  labId,
  s,
  edit,
  exam,
  disabled = false,
  showSummary = true,
}: {
  labId: string;
  s: any;
  edit: (fn: (s: any) => void) => void;
  exam: boolean;
  disabled?: boolean;
  showSummary?: boolean;
}) {
  return (
    <>
      {showSummary && (
        <>
          <div id="selected-section-budget">
            <SectionBudget section={s} />
          </div>
          <Field label="وقت إضافي تقديري بالدقائق">
            <input
              type="number"
              min={0}
              max={1440}
              value={s.expectedMinutes || 0}
              onChange={(e) =>
                edit((x) => (x.expectedMinutes = Number(e.target.value)))
              }
            />
          </Field>
        </>
      )}
      {s.type === "Explanation" && (
        <section className="rich-editor">
          <div className="section-title">
            <h3>كتل المحتوى</h3>
            <div className="actions">
              {[
                ["Text", "نص"],
                ["Image", "صورة"],
                ["Video", "فيديو"],
                ["Simulation", "محاكاة / تطبيق"],
                ...Object.entries(focusKinds).map(([kind, meta]) => [
                  kind,
                  meta.label,
                ]),
              ].map(([kind, title]) => (
                <button
                  key={kind}
                  onClick={() =>
                    edit((x) =>
                      (x.blocks ??= []).push({
                        id: crypto.randomUUID(),
                        kind,
                        title: "",
                        text: "",
                        points: 0,
                        checkpoints: [],
                        ...focusDefaults(kind),
                        ...(kind==='Simulation'?{simulation:defaultTrainingSimulation()}:{}),
                        durationSeconds: 0,
                      }),
                    )
                  }
                >
                  <Plus size={14} />
                  {title}
                </button>
              ))}
            </div>
          </div>
          <small>
            عند إضافة كتل، يجب أن تساوي نقاط الكتل وأسئلة الفيديو والتدريب
            السابق ميزانية القسم عند النشر.
          </small>
          {s.blocks?.map((b: any, i: number) => (
            <div className="question-editor" key={b.id}>
              <div className="section-title">
                <Badge value={b.kind} />
                <button
                  className="icon danger-text"
                  title="حذف الكتلة"
                  onClick={() => edit((x) => x.blocks.splice(i, 1))}
                >
                  <Trash2 size={16} />
                </button>
              </div>
              <div className="form-row">
                <Field label="عنوان الكتلة">
                  <input
                    value={b.title}
                    onChange={(e) =>
                      edit((x) => (x.blocks[i].title = e.target.value))
                    }
                  />
                </Field>
                <Field label="نقاط إكمال الكتلة">
                  <input
                    type="number"
                    min={0}
                    step="0.01"
                    disabled={isFocus(b.kind)}
                    value={b.points}
                    onChange={(e) =>
                      edit((x) => (x.blocks[i].points = Number(e.target.value)))
                    }
                  />
                </Field>
              </div>
              {b.kind === "Simulation" ? <SimulationActivityEditor value={b.simulation} labId={labId} disabled={disabled} onChange={(v:any)=>edit((x:any)=>x.blocks.find((a:any)=>a.id===b.id).simulation=v)}/> : isFocus(b.kind) ? (
                <>
                  <FocusBlock
                    key={b.id + JSON.stringify(b.focusItems)}
                    block={b}
                  />
                  <FocusEditor
                    block={b}
                    disabled={disabled}
                    edit={(fn: any) =>
                      edit((x) => fn(x.blocks.find((v: any) => v.id === b.id)))
                    }
                  />
                </>
              ) : b.kind === "Text" ? (
                <DualLanguageFields
                  disabled={disabled}
                  label="شرح الكتلة"
                  ar={b.text || ""}
                  en={b.textEn || ""}
                  arTitle={b.title || ""}
                  enTitle={b.titleEn || ""}
                  onAr={(v) => edit((x) => (x.blocks[i].text = v))}
                  onEn={(v) => edit((x) => (x.blocks[i].textEn = v))}
                  onArTitle={(v) => edit((x) => (x.blocks[i].title = v))}
                  onEnTitle={(v) => edit((x) => (x.blocks[i].titleEn = v))}
                />
              ) : (
                <>
                  <AssetPicker
                    purpose={b.kind}
                    labId={labId}
                    value={b.assetId}
                    onSelect={(a) =>
                      edit((x) => {
                        const block = x.blocks.find((v: any) => v.id === b.id);
                        if (block) {
                          block.assetId = a.id;
                          block.durationSeconds = a.durationSeconds;
                        }
                      })
                    }
                  />
                  {b.assetId &&
                    (b.kind === "Image" ? (
                      <img
                        className="asset-preview"
                        src={"/api/assets/" + b.assetId + "/content"}
                        alt={b.title || "معاينة صورة"}
                      />
                    ) : (
                      <video
                        className="asset-preview"
                        controls
                        preload="metadata"
                        src={"/api/assets/" + b.assetId + "/content"}
                      />
                    ))}
                </>
              )}
              {b.kind === "Video" && (
                <>
                  <p>
                    مدة الملف: {Math.round(b.durationSeconds || 0)} ثانية.
                    تستخدم المنصة هذا الزمن المستخرج من الملف.
                  </p>
                  <Field label="نسبة المشاهدة المطلوبة للفيديو" hint="من1إلى100%. يجب أن تقع جميع أسئلة الفيديو قبل هذا الحد أو عنده؛ الخادم يمنع النشر بخلاف ذلك."><input type="number" min={1} max={100} step={1} value={b.requiredWatchPercent??100} onChange={e=>edit(x=>x.blocks[i].requiredWatchPercent=Number(e.target.value))}/></Field>
                  <button
                    disabled={!b.assetId}
                    title={!b.assetId ? "ارفع الفيديو أولًا" : ""}
                    onClick={() =>
                      edit((x) =>
                        x.blocks[i].checkpoints.push({
                          id: crypto.randomUUID(),
                          seconds: Math.min(
                            5,
                            Math.max(0.5, (b.durationSeconds || 10) / 2),
                          ),
                          points: 0,
                          question: {
                            id: crypto.randomUUID(),
                            type: "SingleChoice",
                            text: "سؤال سؤال الفيديو",
                            weight: 1,
                            options: [
                              {
                                id: crypto.randomUUID(),
                                text: "نعم",
                                correct: true,
                              },
                              {
                                id: crypto.randomUUID(),
                                text: "لا",
                                correct: false,
                              },
                            ],
                          },
                        }),
                      )
                    }
                  >
                    <Plus size={15} />
                    سؤال فيديو
                  </button>
                  {b.checkpoints?.map((cp: any, j: number) => (
                    <CheckpointEditor
                      key={cp.id}
                      cp={cp}
                      duration={b.durationSeconds}
                      edit={(fn: any) =>
                        edit((x) =>
                          fn(
                            x.blocks.find((v: any) => v.id === b.id)
                              .checkpoints[j],
                          ),
                        )
                      }
                      onDelete={() =>
                        edit((x) =>
                          x.blocks
                            .find((v: any) => v.id === b.id)
                            .checkpoints.splice(j, 1),
                        )
                      }
                    />
                  ))}
                </>
              )}
              <div className="actions">
                <button
                  disabled={i === 0}
                  onClick={() =>
                    edit((x) => {
                      [x.blocks[i - 1], x.blocks[i]] = [
                        x.blocks[i],
                        x.blocks[i - 1],
                      ];
                    })
                  }
                >
                  لأعلى
                </button>
                <button
                  disabled={i === (s.blocks?.length || 0) - 1}
                  onClick={() =>
                    edit((x) => {
                      [x.blocks[i + 1], x.blocks[i]] = [
                        x.blocks[i],
                        x.blocks[i + 1],
                      ];
                    })
                  }
                >
                  لأسفل
                </button>
              </div>
            </div>
          ))}
        </section>
      )}
      {s.type === "Task" && (
        <section className="rich-editor">
          <TaskTypeSelector section={s} edit={edit} disabled={disabled}/>
          <TaskConfiguration section={s} edit={edit} disabled={disabled}/>
          {s.taskMode === "LinkPool" && (
            <div className="task-zip-card">
              <p>
                أضف مواقع CTF أو الاختبار مع فلاغ لكل رابط. يحصل الطالب على رابط
                عشوائي ثابت؛ لا يرسل الخادم بقية الروابط أو الفلاغات. لا يجلب
                الخادم محتوى المواقع.
              </p>
              {(s.taskVariants || []).map((v: any, i: number) => (
                <div className="task-variant" key={v.id}>
                  <h3>رابط المهمة {i + 1}</h3>
                  <Field label={"اسم الرابط " + (i + 1)}>
                    <input
                      value={v.name || ""}
                      maxLength={160}
                      onChange={(e) =>
                        edit(
                          (x: any) => (x.taskVariants[i].name = e.target.value),
                        )
                      }
                    />
                  </Field>
                  <Field label={"عنوان الموقع " + (i + 1)}>
                    <input
                      type="url"
                      dir="ltr"
                      value={v.url || ""}
                      placeholder="https://ctf.example/challenge"
                      onChange={(e) =>
                        edit((x: any) => {
                          x.taskVariants[i].url = e.target.value;
                          x.taskVariants[i].flagHash = "";
                        })
                      }
                    />
                  </Field>
                  {!v.flags?.length&&<>
                  <Field label={"محتوى فلاغ الرابط " + (i + 1)} hint="أدخل المحتوى فقط دون البادئة أو الأقواس؛ تضيف المنصة بادئة الإدارة.">
                    <input
                      type="password"
                      autoComplete="new-password"
                      value={v.newFlag || ""}
                      onChange={(e) =>
                        edit(
                          (x: any) =>
                            (x.taskVariants[i].newFlag =
                              e.target.value || undefined),
                        )
                      }
                    />
                  </Field>
                  <Field label={"قالب تلميح الفلاغ "+(i+1)} hint="عام للطالب، مثل flag{***.***.*.*}. لا تضع أحرف الحل؛ يُنشأ تلقائيًا عند تعيين فلاغ جديد."><input dir="ltr" value={v.flagHint||''} maxLength={560} onChange={e=>edit((x:any)=>x.taskVariants[i].flagHint=e.target.value)}/></Field>
                  <small>
                    {v.flagHash
                      ? "الفلاغ محفوظ؛ اتركه فارغًا للإبقاء عليه."
                      : "أدخل الفلاغ الخاص بهذا الرابط؛ تغييره يحتاج تأكيد الفلاغ."}
                  </small>
                  </>}
                  <VariantFlagEditor variant={v} section={s} disabled={disabled} edit={(fn:any)=>edit((x:any)=>fn(x.taskVariants[i]))}/>
                  <button
                    type="button"
                    onClick={() =>
                      edit((x: any) => x.taskVariants.splice(i, 1))
                    }
                  >
                    إزالة الرابط {i + 1}
                  </button>
                </div>
              ))}
              <button
                type="button"
                disabled={(s.taskVariants || []).length >= 50}
                onClick={() =>
                  edit((x: any) => {
                    x.taskVariants ??= [];
                    x.taskVariants.push({
                      id: crypto.randomUUID(),
                      url: "",
                      name: "",
                      flagHash: "",
                    });
                  })
                }
              >
                إضافة رابط للمهمة
              </button>
            </div>
          )}
          {s.taskMode === "ZipPool" && (
            <div className="task-zip-card">
              <p>
                أضف ملفات ZIP جاهزة للتحليل. يخصص الخادم ملفًا عشوائيًا ثابتًا
                للطالب؛ يحمّله ويفك الضغط على جهازه، ثم يرسل الفلاغ الخاص به. لا
                تفك المنصة الضغط ولا تشغّل المحتوى.
              </p>
              <p>
                يمكن أن يُخصص الملف نفسه لأكثر من طالب. أضف ملفًا مختلفًا
                وفلاغًا مناسبًا لكل نسخة. الحد 50 ملفًا.
              </p>
              {(s.taskVariants || []).map((v: any, i: number) => (
                <div className="task-variant" key={v.id}>
                  <h3>ملف المهمة {i + 1}</h3>
                  <AssetPicker
                    purpose="TaskZip"
                    labId={labId}
                    value={
                      v.assetId &&
                      v.assetId !== "00000000-0000-0000-0000-000000000000"
                        ? v.assetId
                        : undefined
                    }
                    onSelect={(a) =>
                      edit((x: any) => {
                        const t = x.taskVariants[i];
                        if (t.assetId !== a.id) {
                          t.flagHash = "";
                          t.newFlag = undefined;
                        }
                        Object.assign(t, {
                          assetId: a.id,
                          name: a.name,
                          sha256: a.sha256,
                          bytes: a.bytes,
                        });
                      })
                    }
                  />
                  {v.name && (
                    <strong>
                      {v.name} · {(v.bytes / 1024 / 1024).toFixed(2)} MB
                    </strong>
                  )}
                  {v.sha256 && (
                    <>
                      <small>SHA-256 للملف المضغوط كما سيُنزله الطالب</small>
                      <code>{v.sha256}</code>
                    </>
                  )}
                  {!v.flags?.length&&<>
                  <Field
                    label={`محتوى فلاغ الملف ${i + 1}`}
                    hint={
                      v.flagHash
                        ? "الفلاغ محفوظ؛ اتركه فارغًا للإبقاء عليه، أو أدخل بديلًا."
                        : "أدخل المحتوى فقط دون البادئة أو الأقواس؛ تضيف المنصة بادئة الإدارة."
                    }
                  >
                    <input
                      disabled={
                        !v.assetId ||
                        v.assetId === "00000000-0000-0000-0000-000000000000"
                      }
                      type="password"
                      autoComplete="new-password"
                      value={v.newFlag || ""}
                      onChange={(e) =>
                        edit(
                          (x: any) =>
                            (x.taskVariants[i].newFlag =
                              e.target.value || undefined),
                        )
                      }
                    />
                  </Field>
                  <Field label={`قالب تلميح الفلاغ ${i+1}`} hint="عام للطالب، نجوم وفواصل داخل الأقواس فقط. يُنشأ تلقائيًا للفلاغ الجديد."><input dir="ltr" value={v.flagHint||''} maxLength={560} onChange={e=>edit((x:any)=>x.taskVariants[i].flagHint=e.target.value)}/></Field>
                  </>}
                  <VariantFlagEditor variant={v} section={s} disabled={disabled} edit={(fn:any)=>edit((x:any)=>fn(x.taskVariants[i]))}/>
                  <Field
                    label={`هاش متوقع للتحقق — اختياري للملف ${i + 1}`}
                    hint="لا تحتاج كتابته؛ استخدمه فقط إن كان لديك SHA-256 تريد مقارنته عند الحفظ."
                  >
                    <input
                      dir="ltr"
                      value={v.expectedSha256 || ""}
                      onChange={(e) =>
                        edit(
                          (x: any) =>
                            (x.taskVariants[i].expectedSha256 = e.target.value),
                        )
                      }
                    />
                  </Field>
                  <button
                    type="button"
                    onClick={() =>
                      edit((x: any) => x.taskVariants.splice(i, 1))
                    }
                  >
                    إزالة ارتباط الملف {i + 1}
                  </button>
                </div>
              ))}
              <button
                type="button"
                disabled={(s.taskVariants || []).length >= 50}
                onClick={() =>
                  edit((x: any) => {
                    x.taskVariants ??= [];
                    x.taskVariants.push({
                      id: crypto.randomUUID(),
                      assetId: undefined,
                      name: "",
                      sha256: "",
                      flagHash: "",
                    });
                  })
                }
              >
                <Plus size={16} />
                إضافة ملف ZIP للمهمة
              </button>
            </div>
          )}
          {s.taskMode === "Personalized" && (
            <>
              <p>
                ارفع قالب TXT يتضمن {"{{FLAG_BASE64}}"} أو {"{{FLAG_HEX}}"} أو{" "}
                {"{{FLAG}}"}. يمكنك إضافة {"{{USERNAME}}"}. لا يُعرض القالب
                الأصلي للطالب.
              </p>
              <AssetPicker
                purpose="TaskTemplate"
                labId={labId}
                value={s.templateAssetId}
                onSelect={(a) => edit((x) => (x.templateAssetId = a.id))}
              />
            </>
          )}
        </section>
      )}
      {!exam && s.type !== "SectionTest" && (
        <ClarificationEditor section={s} edit={edit} disabled={disabled} />
      )}
      {!!s.practice?.some((p:any)=>p.type!=="Rubric") && (
        <section className="rich-editor legacy-practice">
          <div className="section-title">
            <h3>تدريب سابق محفوظ للتوافق</h3>
            <p>
              لا يمكن استرجاع الحل النصي من بصمات الإجابات القديمة. أضف توضيحات
              جديدة بنص الحل؛ لا تُحذف درجات النتائج السابقة.
            </p>
            <button
              onClick={() =>
                edit((x) =>
                  (x.practice ??= []).push({
                    id: crypto.randomUUID(),
                    text: "تدريب جديد",
                    hint: "",
                    points: 0,
                    answerHashes: [],
                  }),
                )
              }
            >
              <Plus size={16} />
              تدريب
            </button>
          </div>
          {s.practice?.map((p: any, i: number) => p.type==="Rubric"?null:(
            <div className="question-editor" key={p.id}>
              <Field label="نص التدريب">
                <input
                  value={p.text}
                  onChange={(e) =>
                    edit((x) => (x.practice[i].text = e.target.value))
                  }
                />
              </Field>
              <div className="form-row">
                <Field label="نقاط التدريب">
                  <input
                    type="number"
                    min={0}
                    step="0.01"
                    value={p.points}
                    onChange={(e) =>
                      edit(
                        (x) => (x.practice[i].points = Number(e.target.value)),
                      )
                    }
                  />
                </Field>
                <Field label="تلميح">
                  <input
                    value={p.hint}
                    onChange={(e) =>
                      edit((x) => (x.practice[i].hint = e.target.value))
                    }
                  />
                </Field>
              </div>
              <Field
                label="الإجابات المقبولة: إجابة في كل سطر"
                hint={
                  p.answerHashes?.length
                    ? "هناك إجابات محفوظة كمجزّآت. الكتابة هنا تستبدلها."
                    : "أدخل إجابة واحدة على الأقل قبل النشر."
                }
              >
                <textarea
                  rows={3}
                  value={p.acceptedAnswers?.join("\n") || ""}
                  onChange={(e) =>
                    edit(
                      (x) =>
                        (x.practice[i].acceptedAnswers =
                          e.target.value.split("\n")),
                    )
                  }
                />
              </Field>
              <button
                className="danger-text"
                onClick={() => edit((x) => x.practice.splice(i, 1))}
              >
                حذف التدريب
              </button>
            </div>
          ))}
          <small>
            نقاط التدريب جزء من ميزانية القسم وليست إضافة فوقها. الميزانية
            الأساسية المتبقية:{" "}
            {s.points -
              (s.practice || []).reduce((a: number, p: any) => a + p.points, 0)}
          </small>
        </section>
      )}
    </>
  );
}
export function PreviewPlayer({
  labId,
  onClose,
}: {
  labId: string;
  onClose: () => void;
}) {
  const q = useData("/manage/labs/" + labId + "/preview"),
    [selected, setSelected] = useState(""),
    [contentLanguage, setContentLanguage] = useState<ContentLang>("en"),
    [attempt, setAttempt] = useState<any>(null),
    [answers, setAnswers] = useState<Record<string, string[]>>({}),
    [result, setResult] = useState<any>(null),
    { busy, run } = useAction();
  const sections = q.data
      ? [
          ...q.data.definition.modules.flatMap((m: any) => m.sections),
          ...(q.data.definition.finalTest ? [q.data.definition.finalTest] : []),
        ]
      : [],
    s = sections.find((s: any) => s.id === selected) || sections[0];
  return (
    <Modal trackChanges={false} title="معاينة الطالب — بلا نتائج طالب رسمية" onClose={onClose}>
      <div className="notice">
        هذه تجربة معزولة للمحتوى المحفوظ والتصحيح. نقاط الفيديو والقراءة في
        المعاينة لا تُسجل.
      </div>
      {q.error && <ErrorBox text={q.error} />}
      <select
        aria-label="قسم المعاينة"
        value={s?.id || ""}
        onChange={(e) => {
          setSelected(e.target.value);
          setAttempt(null);
          setResult(null);
          setAnswers({});
        }}
      >
        {sections.map((s: any) => (
          <option key={s.id} value={s.id}>
            {s.title}
          </option>
        ))}
      </select>
      {s && (
        <ContentLanguageScope language={contentLanguage}>
          {sectionHasTranslation(s) && <ContentLanguageButton language={contentLanguage} onChange={setContentLanguage}/>}
          <BilingualText ar={s.content || ""} en={s.contentEn} titleAr={s.title} titleEn={s.titleEn} />
          {s.blocks?.map((b: any) => (
            <section key={b.id}>
              {b.kind === "Simulation" ? <SimulationLauncher activity={b.simulation} previewLabId={labId} sectionId={s.id} activityId={b.id}/> : isFocus(b.kind) ? (
                <FocusBlock block={{...b, title:contentText(b.title,b.titleEn,contentLanguage).text, text:contentText(b.text,b.textEn,contentLanguage).text}} continuous />
              ) : b.kind === "Text" ? (
                <BilingualText ar={b.text || ""} en={b.textEn} titleAr={b.title} titleEn={b.titleEn} />
              ) : b.kind === "Image" ? (
                <>
                <h3 dir={contentText(b.title,b.titleEn,contentLanguage).language === "en" ? "ltr" : "rtl"}>{contentText(b.title,b.titleEn,contentLanguage).text}</h3>
                <img className="asset-preview" src={b.url} alt={contentText(b.title,b.titleEn,contentLanguage).text} />
                </>
              ) : (
                <>
                <h3 dir={contentText(b.title,b.titleEn,contentLanguage).language === "en" ? "ltr" : "rtl"}>{contentText(b.title,b.titleEn,contentLanguage).text}</h3>
                  <video className="asset-preview" controls src={b.url} />
                  <p>
                    {b.checkpoints
                      .map((c: any) => `${c.seconds}s: ${c.question.text}`)
                      .join(" · ")}
                  </p>
                </>
              )}
            </section>
          ))}
          {s.type === "Practical" && <SimulationLauncher activity={s.simulation} previewLabId={labId} sectionId={s.id} activityId={s.id}/>}
          {s.type === "SectionTest" && !attempt && (
            <button
              className="primary"
              disabled={busy}
              onClick={() =>
                run(async () =>
                  setAttempt(
                    await api(
                      "/manage/labs/" +
                        labId +
                        "/preview/sections/" +
                        s.id +
                        "/start",
                      "POST",
                    ),
                  ),
                )
              }
            >
              بدء اختبار المعاينة
            </button>
          )}
          {attempt && (
            <>
              {attempt.questions.map((question: any) => (
                <div className="question" key={question.id}>
                  <h3>{question.text}</h3>
                  {question.imageAssetId && <AssetImage id={question.imageAssetId} className="question-image" alt="صورة السؤال" />}
                  {question.options.map((o: any) => (
                    <label className="answer-option" key={o.id}>
                      <input
                        type={
                          question.type === "MultipleChoice"
                            ? "checkbox"
                            : "radio"
                        }
                        name={"p" + question.id}
                        checked={answers[question.id]?.includes(o.id) || false}
                        onChange={(e) =>
                          setAnswers((x) => ({
                            ...x,
                            [question.id]:
                              question.type === "MultipleChoice"
                                ? e.target.checked
                                  ? [...(x[question.id] || []), o.id]
                                  : (x[question.id] || []).filter(
                                      (v) => v !== o.id,
                                    )
                                : [o.id],
                          }))
                        }
                      />
                      {o.text}
                      {o.imageAssetId && <AssetImage id={o.imageAssetId} className="option-image" alt="صورة الخيار" />}
                    </label>
                  ))}
                </div>
              ))}
              <button
                className="primary"
                disabled={busy}
                onClick={() =>
                  run(async () =>
                    setResult(
                      await api(
                        "/manage/labs/" +
                          labId +
                          "/preview/sections/" +
                          s.id +
                          "/grade",
                        "POST",
                        {
                          questionIds: attempt.questions.map((q: any) => q.id),
                          options: Object.fromEntries(
                            attempt.questions.map((q: any) => [
                              q.id,
                              q.options.map((o: any) => o.id),
                            ]),
                          ),
                          answers,
                        },
                      ),
                    ),
                  )
                }
              >
                تصحيح المعاينة
              </button>
              {result && (
                <div className="notice">
                  {result.passed ? "اجتياز" : "لم تجتز"} · {result.percentage}%
                  · {result.points} نقطة افتراضية
                </div>
              )}
            </>
          )}
          {(s.practice || []).map((p: any) => (
            <PreviewAnswer key={p.id} labId={labId} section={s} practice={p} />
          ))}
          {s.type === "Task" && s.taskMode === "Static" && (
            <PreviewAnswer labId={labId} section={s} />
          )}
        </ContentLanguageScope>
      )}
    </Modal>
  );
}
function PreviewAnswer({
  labId,
  section,
  practice,
}: {
  labId: string;
  section: any;
  practice?: any;
}) {
  const [value, setValue] = useState(""),
    [result, setResult] = useState(""),
    { run, busy } = useAction();
  return (
    <form
      className="panel"
      onSubmit={(e) => {
        e.preventDefault();
        run(async () => {
          const x = await api(
            "/manage/labs/" +
              labId +
              "/preview/sections/" +
              section.id +
              "/verify",
            "POST",
            { answer: value, practiceId: practice?.id },
          );
          setResult(x.correct ? "صحيحة في المعاينة" : "غير صحيحة");
        });
      }}
    >
      <Field label={practice?.text || "علم المهمة"}>
        <input placeholder={practice?undefined:section.flagHint||undefined} value={value} onChange={(e) => setValue(e.target.value)} />
      </Field>
      <button disabled={busy}>تحقق افتراضي</button>
      <p>{result}</p>
    </form>
  );
}
