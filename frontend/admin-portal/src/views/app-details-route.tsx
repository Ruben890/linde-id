import { useEffect } from 'react';
import { Link, useParams } from 'react-router';
import { TenantDetailSkeleton } from '../components/loading/tenant-detail-skeleton.js';
import { adminPaths } from '../configuration/admin-paths.js';
import type { AdminModel } from '../hooks/use-admin.js';
import { TenantDetail } from './tenant-detail.js';

export function AppDetailsRoute({ model }: { model: AdminModel }) {
  const { id } = useParams();
  const { loadApp } = model;
  useEffect(() => {
    if (id) void loadApp(id);
  }, [id, loadApp]);

  if (model.tenant?.id === id && model.tenant) {
    return <TenantDetail key={id} model={model} />;
  }

  if (model.detailFailed === id) {
    return (
      <Link className="btn btn-ghost" to={adminPaths.apps}>
        Volver a apps
      </Link>
    );
  }

  return <TenantDetailSkeleton administrator />;
}
