// Pure display helpers. Completion is still authorized and scored by the server.
export type ContentLang = 'en' | 'ar';
const value = (v: unknown): string => typeof v === 'string' ? v : '';
export function contentText(ar: unknown, en: unknown, preferred: ContentLang): { text: string; language: ContentLang } {
  const a = value(ar), e = value(en);
  if (preferred === 'en' && e.trim()) return { text: e, language: 'en' };
  if (a.trim()) return { text: a, language: 'ar' };
  return { text: e, language: e.trim() ? 'en' : 'ar' };
}
export function sectionHasTranslation(section: any): boolean {
  if (!section) return false;
  const paired = (a: unknown, e: unknown) => !!value(a).trim() && !!value(e).trim();
  return paired(section.title, section.titleEn) || paired(section.content, section.contentEn) ||
    (Array.isArray(section.blocks) && section.blocks.some((b: any) => paired(b.title, b.titleEn) || paired(b.text, b.textEn) || b.focusItems?.some((i:any)=>paired(i.title,i.titleEn)||paired(i.text,i.textEn))));
}
const readingKinds = new Set(['Text', 'Image', 'Checklist', 'Steps', 'Reveal', 'Accordion', 'Callout']);
export function pendingReadingBlocks(blocks: any[], items: any[]): any[] {
  const complete = new Set(items.map(i => i.itemId));
  const seen = new Set<string>();
  return blocks.filter(b => {
    if (!b || typeof b.id !== 'string' || !b.id || !readingKinds.has(b.kind) || complete.has(b.id) || seen.has(b.id)) return false;
    seen.add(b.id); return true;
  });
}
export function completedBlockCount(blocks: any[], items: any[]): number {
  const ids = new Set(blocks.filter(Boolean).map(b => b.id));
  return new Set(items.filter(i => ids.has(i.itemId)).map(i => i.itemId)).size;
}

/** A curriculum module is complete only when the server has completed every section in it. */
export function moduleCompletionStatus(module: any, progress: Record<string, unknown> = {}): boolean {
  const sections = Array.isArray(module?.sections) ? module.sections : [];
  return sections.length > 0 && sections.every((section: any) =>
    typeof section?.id === 'string' && Object.prototype.hasOwnProperty.call(progress, section.id),
  );
}

/** Return the first incomplete module index, or -1 when every module is complete/there is none. */
export function firstIncompleteModuleIndex(states: boolean[]): number {
  return states.findIndex(state => !state);
}

/** Resume an unsubmitted attempt first, otherwise the first server-unfinished section. No writes or clock renewal. */
export function initialSectionId(sections:any[],attempts:any[]=[],progress:Record<string,unknown>={}):string {
 const ids=new Set(sections.map(s=>s.id));
 const active=attempts.filter(a=>!a.submittedAt&&ids.has(a.sectionId)).at(-1);
 const unfinished=sections.find(s=>!Object.prototype.hasOwnProperty.call(progress,s.id));
 return active?.sectionId||unfinished?.id||sections[0]?.id||'';
}

/** One section-level language choice also covers author-paired review children. */
export function focusContentBlock(block:any,language:ContentLang):any {
 return {...block,title:contentText(block.title,block.titleEn,language).text,text:contentText(block.text,block.textEn,language).text,focusItems:(block.focusItems||[]).map((item:any)=>({...item,title:contentText(item.title,item.titleEn,language).text,text:contentText(item.text,item.textEn,language).text}))};
}
