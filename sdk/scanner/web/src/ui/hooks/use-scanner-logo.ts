import { useEffect, useState } from 'react';

export function useScannerLogo(url: string | undefined, file: File | undefined): string | undefined {
  const [local, setLocal] = useState<{ file: File; url: string }>();
  useEffect(() => {
    if (!file) {
      setLocal(undefined);
      return;
    }
    const objectUrl = URL.createObjectURL(file);
    setLocal({ file, url: objectUrl });
    return () => URL.revokeObjectURL(objectUrl);
  }, [file]);

  return local && local.file === file ? local.url : url;
}
