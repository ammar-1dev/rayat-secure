import { Field } from "./ui";
export function CheckpointEditor({ cp, duration, edit, onDelete }: any) {
  const q = cp.question;
  return (
    <div className="checkpoint-editor" id={"checkpoint-" + cp.id}>
      <div className="form-row">
        <Field
          label="موعد سؤال الفيديو بالثواني"
          hint={`أكبر من صفر وأقل من ${duration} ثانية`}
        >
          <input
            type="number"
            min={0.1}
            step="0.1"
            max={Math.max(0, duration - 0.1)}
            value={cp.seconds}
            onChange={(e) =>
              edit((x: any) => (x.seconds = Number(e.target.value)))
            }
          />
        </Field>
        <Field label="أسئلة الفيديو">
          <input
            type="number"
            min={0}
            step="0.01"
            value={cp.points}
            onChange={(e) =>
              edit((x: any) => (x.points = Number(e.target.value)))
            }
          />
        </Field>
      </div>
      <Field label="نوع سؤال الفيديو">
        <select
          value={q.type}
          onChange={(e) =>
            edit((x: any) => {
              x.question.type = e.target.value;
              if (e.target.value === "TrueFalse")
                x.question.options = [
                  { id: crypto.randomUUID(), text: "صح", correct: true },
                  { id: crypto.randomUUID(), text: "خطأ", correct: false },
                ];
              else if (e.target.value === "SingleChoice") {
                let found = false;
                x.question.options.forEach((o: any) => {
                  o.correct = !!o.correct && !found;
                  found = found || o.correct;
                });
                if (!found && x.question.options[0])
                  x.question.options[0].correct = true;
              }
            })
          }
        >
          <option value="TrueFalse">صح أو خطأ</option>
          <option value="SingleChoice">اختيار إجابة واحدة</option>
          <option value="MultipleChoice">اختيار عدة إجابات صحيحة</option>
        </select>
      </Field>
      <Field label="سؤال الفيديو">
        <input
          value={q.text}
          onChange={(e) => edit((x: any) => (x.question.text = e.target.value))}
        />
      </Field>
      <small>
        {q.type === "MultipleChoice"
          ? "حدد كل الخيارات الصحيحة؛ التصحيح يتطلب المجموعة كاملة دون خيارات إضافية."
          : "حدد إجابة صحيحة واحدة."}
      </small>
      {q.options.map((o: any, k: number) => (
        <div className="option-editor" key={o.id}>
          <input
            aria-label={"إجابة صحيحة " + (k + 1)}
            name={"correct-" + cp.id}
            type={q.type === "MultipleChoice" ? "checkbox" : "radio"}
            checked={o.correct}
            onChange={(e) =>
              edit((x: any) => {
                if (x.question.type === "MultipleChoice")
                  x.question.options[k].correct = e.target.checked;
                else
                  x.question.options.forEach(
                    (a: any, i: number) => (a.correct = i === k),
                  );
              })
            }
          />
          <input
            aria-label={"خيار سؤال الفيديو " + (k + 1)}
            readOnly={q.type === "TrueFalse"}
            value={o.text}
            onChange={(e) =>
              edit((x: any) => (x.question.options[k].text = e.target.value))
            }
          />
          {q.type !== "TrueFalse" && (
            <button
              type="button"
              disabled={q.options.length <= 2}
              onClick={() => edit((x: any) => x.question.options.splice(k, 1))}
            >
              حذف
            </button>
          )}
        </div>
      ))}
      {q.type !== "TrueFalse" && (
        <button
          type="button"
          disabled={q.options.length >= 12}
          onClick={() =>
            edit((x: any) =>
              x.question.options.push({
                id: crypto.randomUUID(),
                text: "خيار جديد",
                correct: false,
              }),
            )
          }
        >
          إضافة خيار
        </button>
      )}
      <button type="button" className="danger-text" onClick={onDelete}>
        حذف سؤال الفيديو
      </button>
    </div>
  );
}
