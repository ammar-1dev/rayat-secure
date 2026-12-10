import { useState } from 'react';
import { Field } from './ui';
export const STUDY_LEVELS = [
  ['Bachelor', 1, 'بكالوريوس — السنة الأولى'], ['Bachelor', 2, 'بكالوريوس — السنة الثانية'],
  ['Bachelor', 3, 'بكالوريوس — السنة الثالثة'], ['Bachelor', 4, 'بكالوريوس — السنة الرابعة'],
  ['Diploma', 1, 'دبلوم — السنة الأولى'], ['Diploma', 2, 'دبلوم — السنة الثانية'],
] as const;
export function academicLabel(program: string | undefined, year: number) {
  return STUDY_LEVELS.find(([p, y]) => p === (program || 'Bachelor') && y === year)?.[2] || 'بيانات قديمة — تحتاج تحديث المستوى';
}
/** One six-option selector everywhere, with explicit year/program fields sent to the server. */
export function AcademicFields({ program = 'Bachelor', year = 1 }: { program?: string; year?: number }) {
  const valid = STUDY_LEVELS.some(([p,y]) => p === program && y === year);
  const [level, setLevel] = useState(valid ? program + ':' + year : '');
  const [selectedProgram, selectedYear] = level.split(':');
  return <>
    <Field label="المستوى الدراسي" hint="بكالوريوس: أربع سنوات فقط. دبلوم: سنتان.">
      <select name="academicLevel" value={level} required onChange={e => setLevel(e.target.value)}>
        {!valid && <option value="" disabled>اختر المستوى الصحيح لتحديث بياناتك</option>}
        {STUDY_LEVELS.map(([p,y,title]) => <option key={p+y} value={p+':'+y}>{title}</option>)}
      </select>
    </Field>
    <input type="hidden" name="studyProgram" value={selectedProgram || ''}/>
    <input type="hidden" name="academicYear" value={selectedYear || ''}/>
  </>;
}
