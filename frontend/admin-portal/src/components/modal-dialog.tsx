import { useLayoutEffect, useRef, type ReactNode } from 'react';

export function ModalDialog({
  title,
  busy,
  onDismiss,
  children,
}: {
  title: string;
  busy?: boolean;
  onDismiss: () => void;
  children: ReactNode;
}) {
  const dialog = useRef<HTMLDialogElement>(null);
  useLayoutEffect(() => {
    const element = dialog.current;
    if (!element) return;
    const opener = document.activeElement instanceof HTMLElement ? document.activeElement : null;
    element.showModal();
    return () => {
      element.close();
      if (opener?.isConnected) opener.focus();
    };
  }, []);

  return (
    <dialog
      ref={dialog}
      aria-label={title}
      onCancel={(event) => {
        event.preventDefault();
        if (!busy) onDismiss();
      }}
      className="fixed inset-0 m-auto max-h-[calc(100dvh-2rem)] w-[calc(100%-2rem)] max-w-2xl overflow-auto overscroll-contain rounded-2xl border border-base-300 bg-base-100 p-5 text-base-content shadow-2xl backdrop:bg-neutral/45 sm:p-7"
    >
      {children}
    </dialog>
  );
}
