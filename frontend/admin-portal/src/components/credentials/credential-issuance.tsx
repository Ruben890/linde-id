import { useId, type JSX } from 'react';
import type { AdminModel } from '../../hooks/use-admin.js';
import { useCredentialIssuance } from '../../hooks/use-credential-issuance.js';
import {
  CredentialStep,
  credentialSteps,
  environments,
  environmentLabels,
} from '../../models/credentials/configuration.js';
import type { DeploymentEnvironment } from '../../models/contracts.js';
import { Field } from '../field.js';

export function CredentialIssuance({
  model,
  close,
  complete,
}: {
  model: AdminModel;
  close: () => void;
  complete: (environment: DeploymentEnvironment) => void;
}): JSX.Element {
  const form = useCredentialIssuance(model, complete);
  const title = useId();
  return (
    <form
      onSubmit={form.submit}
      onChange={form.change}
      aria-labelledby={title}
      className="card border border-base-300 bg-base-100 p-6 sm:p-8 max-w-2xl space-y-7"
    >
      <div>
        <p className="text-sm text-primary font-semibold mb-2">Credenciales de integración</p>
        <h2 id={title} ref={form.heading} tabIndex={-1} className="text-2xl font-semibold">
          Generar API key
        </h2>
      </div>
      <ol className="steps w-full text-sm" aria-label="Pasos para generar la clave">
        {credentialSteps.map(({ step, label }) => (
          <li
            key={step}
            className={step === form.step ? 'step step-primary' : 'step'}
            aria-current={step === form.step ? 'step' : undefined}
          >
            {label}
          </li>
        ))}
      </ol>
      {form.step === CredentialStep.Environment && (
        <fieldset className="grid gap-3" disabled={model.busy}>
          <legend className="font-semibold mb-3">¿Dónde se utilizará?</legend>
          {environments.map(({ value, label, description }) => (
            <label
              key={value}
              className="flex items-center gap-4 border border-base-300 rounded-xl p-4 cursor-pointer has-[:checked]:border-primary has-[:checked]:bg-primary/5"
            >
              <input
                type="radio"
                name="environment"
                className="radio radio-primary"
                value={value}
                checked={form.environment === value}
                onChange={() => form.setEnvironment(value)}
              />
              <span>
                <strong className="block">{label}</strong>
                <span className="text-sm text-base-content/70">{description}</span>
              </span>
            </label>
          ))}
          <p className="text-sm text-base-content/70">
            La clave solo será aceptada por la API del entorno elegido.
          </p>
        </fieldset>
      )}
      {form.step === CredentialStep.Validity && (
        <fieldset disabled={model.busy} className="space-y-4">
          <legend className="font-semibold mb-3">Define la vigencia</legend>
          <Field
            name="keyDays"
            label="Días de validez"
            type="number"
            inputMode="numeric"
            min={1}
            max={365}
            step={1}
            required
            value={form.days}
            onChange={(event) => form.setDays(Number(event.target.value))}
          />
          <p className="text-sm text-base-content/70">
            Entre 1 y 365 días desde su emisión. Podrás rotarla o revocarla antes.
          </p>
        </fieldset>
      )}
      {form.step === CredentialStep.Confirm && (
        <section className="space-y-5">
          <h3 className="font-semibold">Revisa antes de generar</h3>
          <dl className="grid grid-cols-2 gap-4 rounded-xl bg-base-200 p-5 text-sm">
            <dt>Organización</dt>
            <dd className="font-medium break-words">{model.tenant?.name}</dd>
            <dt>Entorno</dt>
            <dd className="font-semibold">{environmentLabels[form.environment]}</dd>
            <dt>Vigencia</dt>
            <dd>{form.days} días</dd>
            <dt>Permisos</dt>
            <dd>Crear y consultar verificaciones</dd>
          </dl>
          <p className="text-sm text-base-content/70">
            Se guardará cifrada. Solo se podrá copiar; cada copia quedará auditada.
          </p>
        </section>
      )}
      <div className="flex flex-wrap gap-3 border-t border-base-300 pt-5">
        {form.step !== CredentialStep.Environment && (
          <button className="btn btn-outline" type="button" disabled={model.busy} onClick={form.back}>
            Anterior
          </button>
        )}
        <button className="btn btn-primary" disabled={model.busy}>
          {form.step === CredentialStep.Confirm ? 'Generar clave' : 'Continuar'}
        </button>
        <button className="btn btn-ghost" type="button" disabled={model.busy} onClick={close}>
          Cancelar
        </button>
      </div>
    </form>
  );
}
