export type AttemptDraft = {
  answers: Record<string, string[]>;
  reviewQuestionIds: string[];
  currentQuestionId: string;
};
export function saveAttemptDraft(attemptId: string, draft: AttemptDraft, storage?: Pick<Storage, 'setItem'>): void;
export function readAttemptDraft(attemptId: string, storage?: Pick<Storage, 'getItem'>): AttemptDraft | null;
export function clearAttemptDraftIfUnchanged(attemptId: string, saved: AttemptDraft, storage?: Pick<Storage, 'getItem' | 'removeItem'>): void;
