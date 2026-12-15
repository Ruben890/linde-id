import type { JSX } from 'react';
import { ArrowLeft } from '@phosphor-icons/react';
import type { AdminModel } from '../hooks/use-admin.js';
import { useCompanySections } from '../hooks/use-company-sections.js';
import { CompanySection, companySections } from '../models/companies/detail.js';
import { TenantOverview } from './tenant/overview.js';
import { TenantCredentials } from './tenant/credentials.js';
import { TenantAccess } from './tenant/access.js';
import { CredentialIssuance } from '../components/credentials/credential-issuance.js';
import { DocumentPolicy } from './tenant/document-policy.js';
import { ConnectorKeys } from '../components/connector-keys.js';

export function TenantDetail({ model }: { model: AdminModel }): JSX.Element {
  const page = useCompanySections();
  const tenant = model.tenant!;
  return (
    <div className="space-y-7">
      <button type="button" className="btn btn-ghost btn-sm px-0" onClick={model.back}>
        <ArrowLeft size={18} aria-hidden="true" />
        Volver a apps
      </button>
      <header className="flex flex-wrap items-start justify-between gap-4">
        <div className="min-w-0 max-w-full space-y-2">
          <p className="text-xs font-semibold uppercase tracking-widest text-primary">
            Administración de app
          </p>
          <h1 className="text-3xl font-semibold break-words">{tenant.name}</h1>
          <dl className="flex flex-wrap gap-x-6 gap-y-2 text-sm">
            {tenant.appId && (
              <div>
                <dt className="text-base-content/65">ID de la app</dt>
                <dd className="font-mono break-all">{tenant.appId}</dd>
              </div>
            )}
            <div>
              <dt className="text-base-content/65">Entorno</dt>
              <dd>{tenant.environment ?? model.identity?.environment}</dd>
            </div>
            <div>
              <dt className="text-base-content/65">Tenant ID</dt>
              <dd className="font-mono break-all">{tenant.id}</dd>
            </div>
          </dl>
        </div>
        <span
          className={
            tenant.isEnabled ? 'badge badge-success badge-outline' : 'badge badge-error badge-outline'
          }
        >
          {tenant.isEnabled ? 'Entorno activo' : 'Entorno suspendido'}
        </span>
      </header>
      <nav aria-label="Secciones del entorno" className="flex flex-wrap gap-2 border-b border-base-300 pb-3">
        {companySections.map(({ value, label }) => (
          <button
            type="button"
            key={value}
            className={page.section === value ? 'btn btn-primary btn-sm' : 'btn btn-ghost btn-sm'}
            aria-current={page.section === value ? 'page' : undefined}
            disabled={model.busy}
            onClick={() => page.select(value)}
          >
            {label}
          </button>
        ))}
      </nav>
      {page.section === CompanySection.Overview && <TenantOverview model={model} />}
      {page.section === CompanySection.Credentials && !page.issuing && (
        <TenantCredentials model={model} create={page.startIssuing} environment={page.environment} />
      )}
      {page.section === CompanySection.Credentials && page.issuing && (
        <CredentialIssuance model={model} close={page.closeIssuing} complete={page.completeIssuing} />
      )}
      {page.section === CompanySection.Access && (
        <TenantAccess model={model} action={page.access} select={page.setAccess} />
      )}
      {page.section === CompanySection.Documents && (
        <DocumentPolicy key={tenant.id} client={model.client} tenantId={tenant.id} />
      )}
      {page.section === CompanySection.Connectors && (
        <div className="card border border-base-300 bg-base-100 p-6 sm:p-8">
          <ConnectorKeys client={model.client} tenant={tenant.id} />
        </div>
      )}
    </div>
  );
}
