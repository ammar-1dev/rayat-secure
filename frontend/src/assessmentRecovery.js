const key = attemptId => `rayat-assessment-draft:${attemptId}`;

/** @param {{id:string,held:boolean}|null} previous @param {{id:string,held:boolean}} current */
export function holdReleaseNeedsReload(previous, current) {
  return !!previous && previous.id === current.id && previous.held && !current.held;
}

/** @typedef {{answers:Record<string,string[]>,reviewQuestionIds:string[],currentQuestionId:string}} AttemptDraft */

/** @param {string} attemptId @param {AttemptDraft} draft @param {Pick<Storage,'setItem'>} [storage] */
export function saveAttemptDraft(attemptId, draft, storage = sessionStorage) {
  if (!attemptId) return;
  try { storage.setItem(key(attemptId), JSON.stringify(draft)); } catch { /* storage may be unavailable or full */ }
}

/** @param {string} attemptId @param {Pick<Storage,'getItem'>} [storage] @returns {AttemptDraft|null} */
export function readAttemptDraft(attemptId, storage = sessionStorage) {
  if (!attemptId) return null;
  try {
    const raw = storage.getItem(key(attemptId));
    if (!raw) return null;
    const value = JSON.parse(raw);
    if (!value || typeof value !== 'object' || !value.answers || typeof value.answers !== 'object' || Array.isArray(value.answers)) return null;
    const answers = Object.fromEntries(Object.entries(value.answers).filter(([, ids]) => Array.isArray(ids) && ids.every(id => typeof id === 'string')));
    const reviewQuestionIds = Array.isArray(value.reviewQuestionIds) ? value.reviewQuestionIds.filter(id => typeof id === 'string') : [];
    return { answers, reviewQuestionIds, currentQuestionId: typeof value.currentQuestionId === 'string' ? value.currentQuestionId : '' };
  } catch { return null; }
}

/** @param {string} attemptId @param {AttemptDraft} saved @param {Pick<Storage,'getItem'|'removeItem'>} [storage] */
export function clearAttemptDraftIfUnchanged(attemptId, saved, storage = sessionStorage) {
  try {
    const current = readAttemptDraft(attemptId, storage);
    if (current && JSON.stringify(current) === JSON.stringify(saved)) storage.removeItem(key(attemptId));
  } catch { /* storage may be unavailable */ }
}
