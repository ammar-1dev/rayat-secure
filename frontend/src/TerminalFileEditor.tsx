import { useEffect, useRef, useState } from 'react';
import { Save, X, FileCode2, HelpCircle } from 'lucide-react';

export interface TerminalEditorState {
  path: string;
  displayPath: string;
  content: string;
  exists: boolean;
  canWrite: boolean;
  editor: 'nano' | 'vim';
}

interface Props {
  file: TerminalEditorState;
  busy: boolean;
  onSave: (path: string, content: string) => Promise<boolean>;
  onClose: () => void;
}

/**
 * In-terminal interactive file editor simulating both GNU nano and basic vi/vim
 * against the server-backed virtual filesystem. Never accesses host files.
 */
export function TerminalFileEditor({ file, busy, onSave, onClose }: Props) {
  const [content, setContent] = useState(file.content);
  const [dirty, setDirty] = useState(false);
  const [status, setStatus] = useState(
    file.exists
      ? `[ Read ${file.content.split('\n').length} lines ]${file.canWrite ? '' : ' (Read-only)'}`
      : '[ New File ]'
  );
  const [showHelp, setShowHelp] = useState(false);
  const [vimMode, setVimMode] = useState<'NORMAL' | 'INSERT' | 'COMMAND'>('NORMAL');
  const [vimCmd, setVimCmd] = useState('');
  const [cursorLine, setCursorLine] = useState(1);
  const [cursorCol, setCursorCol] = useState(1);
  const [confirmExit, setConfirmExit] = useState(false);

  const areaRef = useRef<HTMLTextAreaElement>(null);
  const cmdRef = useRef<HTMLInputElement>(null);

  useEffect(() => {
    setContent(file.content);
    setDirty(false);
    setConfirmExit(false);
    setVimMode(file.editor === 'vim' ? 'NORMAL' : 'INSERT');
    requestAnimationFrame(() => areaRef.current?.focus());
  }, [file]);

  function updateCursor() {
    const el = areaRef.current;
    if (!el) return;
    const before = el.value.slice(0, el.selectionStart);
    const lines = before.split('\n');
    setCursorLine(lines.length);
    setCursorCol(lines[lines.length - 1].length + 1);
  }

  async function save(): Promise<boolean> {
    if (!file.canWrite) {
      setStatus('[ Error: Permission denied (read-only) ]');
      return false;
    }
    const ok = await onSave(file.path, content);
    if (ok) {
      setDirty(false);
      setConfirmExit(false);
      setStatus(`[ Wrote ${content.split('\n').length} lines to ${file.displayPath} ]`);
    } else {
      setStatus('[ Error saving file ]');
    }
    return ok;
  }

  function requestExit() {
    if (dirty && file.canWrite && !confirmExit) {
      setConfirmExit(true);
      setStatus('Save modified buffer? (Ctrl+O Save · Ctrl+X Discard & Exit)');
      return;
    }
    onClose();
  }

  async function runVimCommand(raw: string) {
    const cmd = raw.trim();
    setVimCmd('');
    setVimMode('NORMAL');
    if (cmd === 'w') {
      await save();
    } else if (cmd === 'wq' || cmd === 'x') {
      if (await save()) onClose();
    } else if (cmd === 'q!') {
      onClose();
    } else if (cmd === 'q') {
      if (dirty) setStatus('E37: No write since last change (use :q! to override or :wq)');
      else onClose();
    } else {
      setStatus(`Not an editor command: ${cmd}`);
    }
    requestAnimationFrame(() => areaRef.current?.focus());
  }

  function handleKeyDown(e: React.KeyboardEvent<HTMLTextAreaElement>) {
    if (file.editor === 'nano') {
      if ((e.ctrlKey || e.metaKey) && (e.key.toLowerCase() === 'o' || e.key.toLowerCase() === 's')) {
        e.preventDefault();
        save();
        return;
      }
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'x') {
        e.preventDefault();
        requestExit();
        return;
      }
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'g') {
        e.preventDefault();
        setShowHelp((h) => !h);
        return;
      }
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault();
        const el = e.currentTarget;
        const start = content.lastIndexOf('\n', Math.max(0, el.selectionStart - 1)) + 1;
        const endIdx = content.indexOf('\n', el.selectionStart);
        const cutEnd = endIdx === -1 ? content.length : endIdx + 1;
        setContent(content.slice(0, start) + content.slice(cutEnd));
        setDirty(true);
        return;
      }
      return;
    }

    // Basic vi/vim mode handling
    if (vimMode === 'INSERT') {
      if (e.key === 'Escape') {
        e.preventDefault();
        setVimMode('NORMAL');
        setStatus('');
      }
      return;
    }

    if (vimMode === 'NORMAL') {
      if (e.key === ':') {
        e.preventDefault();
        setVimMode('COMMAND');
        setVimCmd('');
        requestAnimationFrame(() => cmdRef.current?.focus());
        return;
      }
      if (['i', 'a', 'o', 'I', 'A', 'O'].includes(e.key) && !e.ctrlKey && !e.metaKey) {
        e.preventDefault();
        setVimMode('INSERT');
        setStatus('-- INSERT --');
        return;
      }
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 's') {
        e.preventDefault();
        save();
        return;
      }
      if (!e.ctrlKey && !e.metaKey && !e.altKey && e.key.length === 1 && !['h', 'j', 'k', 'l'].includes(e.key)) {
        e.preventDefault();
      }
    }
  }

  const linesCount = content.split('\n').length;

  return (
    <div className={`sim-nano is-${file.editor}`} data-terminal-editor={file.editor} dir="ltr">
      <div className="sim-nano-header">
        <span className="sim-nano-title">
          <FileCode2 size={14} />
          {file.editor === 'nano' ? 'GNU nano 7.2' : 'VIM - Vi IMproved'}
        </span>
        <span className="sim-nano-path">{file.displayPath}</span>
        <span className="sim-nano-meta">
          {dirty ? 'Modified' : 'Saved'} · Ln {cursorLine}, Col {cursorCol} · {linesCount}L
        </span>
      </div>

      {showHelp && (
        <div className="sim-nano-help" dir="rtl">
          {file.editor === 'nano'
            ? 'اختصارات nano: Ctrl+O أو Ctrl+S للحفظ · Ctrl+X للخروج · Ctrl+K قص السطر الحالي · Ctrl+G إخفاء المساعدة.'
            : 'اختصارات vi/vim: i للكتابة (INSERT) · Esc للوضع العادي · :w حفظ · :wq حفظ وخروج · :q! خروج بدون حفظ.'}
        </div>
      )}

      <textarea
        ref={areaRef}
        className="sim-nano-buffer"
        aria-label={`محرر الملف ${file.displayPath}`}
        value={content}
        readOnly={!file.canWrite || (file.editor === 'vim' && vimMode !== 'INSERT') || busy}
        spellCheck={false}
        onChange={(e) => {
          setContent(e.target.value);
          setDirty(true);
          setConfirmExit(false);
          updateCursor();
        }}
        onClick={updateCursor}
        onKeyUp={updateCursor}
        onKeyDown={handleKeyDown}
      />

      <div className="sim-nano-status" role="status">
        {file.editor === 'vim' && vimMode === 'COMMAND' ? (
          <form
            className="sim-vim-cmd"
            onSubmit={(e) => {
              e.preventDefault();
              runVimCommand(vimCmd);
            }}
          >
            <span>:</span>
            <input
              ref={cmdRef}
              value={vimCmd}
              onChange={(e) => setVimCmd(e.target.value)}
              onKeyDown={(e) => {
                if (e.key === 'Escape') {
                  e.preventDefault();
                  setVimMode('NORMAL');
                  setVimCmd('');
                  requestAnimationFrame(() => areaRef.current?.focus());
                }
              }}
              aria-label="أمر vim"
            />
          </form>
        ) : (
          <span>
            {file.editor === 'vim' ? `-- ${vimMode} -- ` : ''}
            {status}
          </span>
        )}
      </div>

      <div className="sim-nano-bar">
        <button type="button" disabled={busy || !file.canWrite} onClick={save}>
          <Save size={12} /> <b>^O</b> حفظ
        </button>
        {file.editor === 'vim' && vimMode === 'NORMAL' && (
          <button type="button" onClick={() => { setVimMode('INSERT'); setStatus('-- INSERT --'); areaRef.current?.focus(); }}>
            <b>i</b> وضع الكتابة
          </button>
        )}
        <button type="button" onClick={() => setShowHelp((h) => !h)}>
          <HelpCircle size={12} /> <b>^G</b> مساعدة
        </button>
        <button type="button" className="is-exit" disabled={busy} onClick={requestExit}>
          <X size={12} /> <b>{file.editor === 'nano' ? '^X' : ':q'}</b> {confirmExit ? 'تأكيد الخروج بدون حفظ' : 'خروج'}
        </button>
      </div>
    </div>
  );
}
