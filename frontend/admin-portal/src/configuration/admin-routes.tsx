import { Navigate, Route, Routes } from 'react-router';
import type { AdminClient } from '../api/admin-client.js';
import { AdminLayout } from '../components/layout/admin-layout.js';
import { AppSkeleton } from '../components/loading/app-skeleton.js';
import { CompaniesSkeleton } from '../components/loading/companies-skeleton.js';
import { useAdmin } from '../hooks/use-admin.js';
import { Role } from '../models/contracts.js';
import { Account } from '../views/account.js';
import { AppDetailsRoute } from '../views/app-details-route.js';
import { Companies } from '../views/companies.js';
import { DocumentCatalog } from '../views/document-catalog.js';
import { Login } from '../views/login.js';
import { Workspace } from '../views/workspace.js';
import { adminPaths } from './admin-paths.js';

export function AdminRoutes({ client }: { client: AdminClient }) {
  const model = useAdmin(client);
  if (!model.ready) return <AppSkeleton />;
  if (!model.identity) return <Login model={model} />;

  const administrator = model.identity.role === Role.Administrator;
  const landing = administrator ? adminPaths.apps : adminPaths.workspace;
  return (
    <Routes>
      <Route
        element={<AdminLayout identity={model.identity} message={model.message} logout={model.logout} />}
      >
        <Route index element={<Navigate replace to={landing} />} />
        {administrator && (
          <>
            <Route
              path={adminPaths.apps}
              element={model.loadingView ? <CompaniesSkeleton /> : <Companies model={model} />}
            />
            <Route path={adminPaths.app} element={<AppDetailsRoute model={model} />} />
            <Route path={adminPaths.catalog} element={<DocumentCatalog model={model} />} />
          </>
        )}
        <Route
          path={adminPaths.workspace}
          element={<Workspace client={client} administrator={administrator} />}
        />
        <Route path={adminPaths.account} element={<Account model={model} client={client} />} />
        <Route path="*" element={<Navigate replace to={landing} />} />
      </Route>
    </Routes>
  );
}
