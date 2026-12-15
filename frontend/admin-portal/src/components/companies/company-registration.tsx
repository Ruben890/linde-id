import { useId, type JSX } from 'react';
import { ModalDialog } from '../modal-dialog.js';
import { Field } from '../field.js';
import type { AdminModel } from '../../hooks/use-admin.js';
import { useCompanyRegistration } from '../../hooks/use-company-registration.js';

export function CompanyRegistration({
  model,
  cancel,
}: {
  model: AdminModel;
  cancel: () => void;
}): JSX.Element {
  const form = useCompanyRegistration(model);
  const titleId = useId();
  return (
    <ModalDialog title="Crear App" busy={model.busy} onDismiss={cancel}>
      <form method="post" {...form} aria-labelledby={titleId} className="space-y-5">
        <h2 id={titleId} className="text-2xl font-semibold">
          Crear App
        </h2>
        <Field name="name" label="Nombre de la App" required pattern={'.*\\S.*'} maxLength={150} />
        <Field
          name="website"
          label="Página web de la App (opcional)"
          type="url"
          pattern="https?://.+"
          autoCapitalize="none"
          spellCheck={false}
          maxLength={2048}
        />
        <div className="flex flex-wrap gap-3">
          <button type="submit" className="btn btn-primary min-h-12" disabled={model.busy}>
            Crear App
          </button>
          <button type="button" className="btn btn-ghost min-h-12" onClick={cancel} disabled={model.busy}>
            Cancelar
          </button>
        </div>
        <p role="status" className="text-sm empty:hidden">
          {model.message}
        </p>
      </form>
    </ModalDialog>
  );
}
