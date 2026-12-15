import { useRef, type FormEvent } from 'react';

export function useForm(submit: (data: FormData, key: string) => Promise<unknown>) {
  const key = useRef(crypto.randomUUID());

  const handleSubmit = (event: FormEvent<HTMLFormElement>): void => {
    event.preventDefault();
    const form = event.currentTarget;
    const data = new FormData(form);
    void submit(data, key.current);
  };

  const change = (): void => {
    key.current = crypto.randomUUID();
  };

  return { onSubmit: handleSubmit, onChange: change };
}

export function text(data: FormData, name: string): string {
  return String(data.get(name) ?? '');
}
