import { useEffect, useRef, useState } from 'react';

interface AskNameFormProps {
  initial: string;
  maxLength: number;
  label: string;
  title: string;
  /** Called once: with the name to save, or null when nothing is to be saved. */
  onDone: (name: string | null) => void;
}

/** Edit a name in its row of the list: Enter or leaving the box saves it, Escape does not. */
export default function AskNameForm({ initial, maxLength, label, title, onDone }: AskNameFormProps) {
  const [value, setValue] = useState(initial);
  const inputRef = useRef<HTMLInputElement>(null);
  const doneRef = useRef(false);

  useEffect(() => { inputRef.current?.focus(); inputRef.current?.select(); }, []);

  function finish(save: boolean) {
    if (doneRef.current) return;
    doneRef.current = true;
    const name = value.trim();
    onDone(save && name && name !== initial ? name : null);
  }

  return (
    <form className="ask-thread-rename" onSubmit={(e) => { e.preventDefault(); finish(true); }}>
      <input
        ref={inputRef}
        value={value}
        maxLength={maxLength}
        aria-label={label}
        placeholder={label}
        title={title}
        onChange={(e) => setValue(e.target.value)}
        onBlur={() => finish(true)}
        onKeyDown={(e) => { if (e.key === 'Escape') { e.preventDefault(); e.stopPropagation(); finish(false); } }}
      />
    </form>
  );
}
