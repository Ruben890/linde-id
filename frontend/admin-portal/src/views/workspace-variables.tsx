import { ModalDialog } from '../components/modal-dialog.js';
import type { AdminClient } from '../api/admin-client.js';
import { useWorkspaceVariables } from '../hooks/use-workspace-variables.js';

export function WorkspaceVariables({
  client,
  environmentId,
}: {
  client: AdminClient;
  environmentId: string;
}) {
  const model = useWorkspaceVariables(client, environmentId);
  return (
    <section className="grid gap-4" aria-labelledby="workspace-variables">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2 id="workspace-variables" className="text-xl font-semibold">
          Variables del entorno
        </h2>
        {model.canWrite && !model.editing && (
          <button type="button" className="btn btn-primary" onClick={() => model.setEditing(true)}>
            Nueva variable
          </button>
        )}
      </div>
      {model.loaded && !model.names.length && !model.editing && (
        <div className="rounded-xl border border-dashed border-base-300 bg-base-200/45 px-5 py-8">
          <p className="font-medium">No hay variables para mostrar</p>
          {model.canWrite && (
            <p className="mt-1 text-sm text-base-content/70">Agrega una variable para este entorno.</p>
          )}
        </div>
      )}
      {model.canWrite && model.editing && (
        <ModalDialog title="Nueva variable" busy={model.busy} onDismiss={() => model.setEditing(false)}>
          <form
            aria-labelledby="workspace-new-variable"
            className="grid gap-3"
            onSubmit={(event) => void model.save(event)}
          >
            <h3 id="workspace-new-variable" className="text-xl font-semibold">
              Nueva variable
            </h3>
            <label className="block" htmlFor="workspace-name">
              Nombre
            </label>
            <input
              className="input w-full"
              name="name"
              id="workspace-name"
              required
              maxLength={100}
              pattern="[A-Za-z_][A-Za-z0-9_]*"
            />
            <label className="block" htmlFor="workspace-value">
              Valor
            </label>
            <input
              className="input w-full"
              type="password"
              name="value"
              id="workspace-value"
              autoComplete="off"
              maxLength={8192}
            />
            <div className="flex flex-wrap gap-2">
              <button type="submit" className="btn btn-primary" disabled={model.busy}>
                Guardar variable
              </button>
              <button
                type="button"
                className="btn btn-ghost"
                disabled={model.busy}
                onClick={() => model.setEditing(false)}
              >
                Cancelar
              </button>
            </div>
            <p role="status" className="text-sm empty:hidden">
              {model.message}
            </p>
          </form>
        </ModalDialog>
      )}
      <ul className="divide-y divide-base-300">
        {model.names.map((name) => (
          <li key={name} className="flex flex-wrap items-center gap-3 py-3">
            <code>{name}</code>
            {model.canView && (
              <button type="button" className="btn btn-sm" onClick={() => void model.view(name)}>
                Ver {name}
              </button>
            )}
            {model.canCopy && (
              <button type="button" className="btn btn-sm" onClick={() => void model.copy(name)}>
                Copiar {name}
              </button>
            )}
          </li>
        ))}
      </ul>
      {model.revealed && (
        <div className="flex flex-wrap gap-3">
          <output className="break-all">
            {model.revealed.name} = {model.revealed.value}
          </output>
          <button className="btn btn-sm" type="button" onClick={model.hide}>
            Ocultar valor
          </button>
        </div>
      )}
      <p role="status">{model.message}</p>
    </section>
  );
}
