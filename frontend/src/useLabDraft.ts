import { useEffect, useRef, useState } from "react";
import { api, ApiError } from "./api";
type DraftContext = {
  id: string;
  model: any;
  generation: number;
  saved: number;
  pending: Promise<void> | null;
  conflict: boolean;
};
export function useLabDraft(id: string | undefined, loaded: any) {
  const key = (id || "").toLowerCase(),
    context = useRef<DraftContext | null>(null);
  if (context.current?.id !== key)
    context.current = {
      id: key,
      model: null,
      generation: 0,
      saved: 0,
      pending: null,
      conflict: false,
    };
  const renderedContext = context.current!;
  const [view, setView] = useState<any>({
    model: null,
    dirty: false,
    saveState: "saved",
    saveError: "",
    conflict: false,
  });
  const show = (ctx: DraftContext, patch: any = {}) => {
    if (context.current === ctx)
      setView((old: any) => ({
        ...old,
        model: ctx.model,
        dirty: ctx.generation > ctx.saved,
        conflict: ctx.conflict,
        ...patch,
      }));
  };
  useEffect(() => {
    const ctx = context.current!;
    if (!loaded || loaded.lab?.id?.toLowerCase() !== ctx.id || ctx.model)
      return;
    const m = structuredClone(loaded);
    for (const s of [
      ...m.definition.modules.flatMap((m: any) => m.sections),
      ...(m.definition.finalTest ? [m.definition.finalTest] : []),
    ]) {
      s.blocks ??= [];
      s.practice ??= [];
      s.taskMode ??= "Static";
      /* 17.4.52 — أقسام قديمة قد تفتقد كائن test فتنكسر لوحة وضع التقييم */
      s.test ??= { minutes: 15, count: 1, attempts: 3, cooldownMinutes: 0, passPercentage: 70, allowAnswerReview: true, penalties: [0, 10, 20] };
    }
    ctx.model = m;
    show(ctx, { saveState: "saved", saveError: "" });
  }, [key, loaded]);
  const change = (fn: (m: any) => void) => {
    const ctx = renderedContext;
    if (context.current !== ctx) return;
    if (!ctx.model || ctx.model.lab.firstPublishedAt || ctx.conflict) return;
    const next = structuredClone(ctx.model);
    fn(next);
    ctx.model = next;
    ctx.generation++;
    show(ctx, { saveState: ctx.pending ? "saving" : "dirty", saveError: "" });
  };
  const save = (): Promise<void> => {
    const ctx = renderedContext;
    if (context.current !== ctx)
      return Promise.reject(
        new Error("انتقلت إلى مسودة أخرى؛ لم تطبق العملية القديمة عليها."),
      );
    if (!ctx.model) return Promise.reject(new Error("انتظر تحميل المسودة."));
    if (ctx.conflict)
      return Promise.reject(
        new Error("تعارض نسخة: افتح نسخة جديدة من الباني قبل المتابعة."),
      );
    if (ctx.pending) return ctx.pending;
    if (ctx.saved === ctx.generation) {
      show(ctx, { saveState: "saved", saveError: "" });
      return Promise.resolve();
    }
    // Deferred execution prevents a synchronous no-op from leaving a settled promise in pending.
    const operation = Promise.resolve()
      .then(async () => {
        while (ctx.saved < ctx.generation) {
          if (context.current !== ctx) return;
          const generation = ctx.generation,
            snapshot = structuredClone(ctx.model);
          show(ctx, { saveState: "saving", saveError: "" });
          let result: any;
          for (let attempt = 0; attempt < 3; attempt++) {
            try {
              result = await api("/manage/labs/" + ctx.id, "PUT", {
                ...snapshot.lab,
                definition: snapshot.definition,
              });
              break;
            } catch (e) {
              const status = e instanceof ApiError ? e.status : 0;
              if (status === 409) {
                ctx.conflict = true;
                throw e;
              }
              if ((status !== 0 && status < 500) || attempt === 2) throw e;
              show(ctx, { saveState: "retrying" });
              await new Promise((r) => setTimeout(r, 500 * 2 ** attempt));
            }
          }
          if (context.current !== ctx) return;
          if (!result?.definition || typeof result.revision !== "number")
            throw new Error("لم تصل نسخة محفوظة مؤكدة من الخادم.");
          if (ctx.generation === generation) {
            const { definition, ...lab } = result,
              next = { lab, definition };
            for (const s of [
              ...definition.modules.flatMap((m: any) => m.sections),
              ...(definition.finalTest ? [definition.finalTest] : []),
            ]) {
              const old = [
                ...snapshot.definition.modules.flatMap((m: any) => m.sections),
                ...(snapshot.definition.finalTest
                  ? [snapshot.definition.finalTest]
                  : []),
              ].find((x: any) => x.id === s.id);
              for (const p of s.practice || []) {
                const prior = old?.practice?.find((v: any) => v.id === p.id);
                if (prior?.acceptedAnswers)
                  p.acceptedAnswers = prior.acceptedAnswers;
              }
            }
            ctx.model = next;
          } else
            ctx.model = {
              ...ctx.model,
              lab: { ...ctx.model.lab, revision: result.revision },
            };
          ctx.saved = generation;
          show(ctx);
        }
        show(ctx, { saveState: "saved", saveError: "" });
      })
      .catch((e) => {
        show(ctx, {
          saveState: "error",
          saveError: e.message || "تعذر حفظ المسودة.",
        });
        throw e;
      })
      .finally(() => {
        if (ctx.pending === operation) ctx.pending = null;
      });
    ctx.pending = operation;
    return operation;
  };
  const model = view.model?.lab?.id?.toLowerCase() === key ? view.model : null;
  useEffect(() => {
    if (!model || !view.dirty || view.conflict || model.lab.firstPublishedAt)
      return;
    const timer = setTimeout(() => {
      save().catch(() => {});
    }, 1500);
    return () => clearTimeout(timer);
  }, [model, view.dirty, view.conflict]);
  useEffect(() => {
    const click = (e: MouseEvent) => {
      const a = (e.target as Element)?.closest?.(
        "a[href]",
      ) as HTMLAnchorElement | null;
      if (
        context.current &&
        context.current.generation > context.current.saved &&
        a &&
        a.origin === location.origin &&
        a.pathname !== location.pathname &&
        !confirm("توجد تعديلات لم يؤكد الخادم حفظها. هل تريد المغادرة؟")
      ) {
        e.preventDefault();
        e.stopPropagation();
      }
    };
    document.addEventListener("click", click, true);
    return () => document.removeEventListener("click", click, true);
  }, []);
  return {
    model,
    dirty: !!model && view.dirty,
    change,
    save,
    saveState: view.saveState,
    saveError: view.saveError,
    conflict: view.conflict,
  };
}
