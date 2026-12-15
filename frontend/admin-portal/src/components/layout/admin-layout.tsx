import { Buildings, SignOut, UserCircle } from '@phosphor-icons/react';
import { NavLink, Outlet } from 'react-router';
import { adminPaths } from '../../configuration/admin-paths.js';
import { Role, type Identity } from '../../models/contracts.js';

const navClass =
  'btn btn-ghost justify-start text-base h-12 px-4 whitespace-nowrap aria-[current=page]:underline';

export function AdminLayout({
  identity,
  message,
  logout,
}: {
  identity: Identity;
  message: string;
  logout: () => Promise<void>;
}) {
  const administrator = identity.role === Role.Administrator;
  return (
    <div className="min-h-screen lg:grid lg:grid-cols-[240px_1fr]">
      <aside className="border-b lg:border-r border-base-300 bg-base-100 p-4 lg:py-8 flex flex-col gap-4 lg:gap-8 lg:sticky lg:top-0 lg:h-screen">
        <p className="font-bold text-xl text-base-content px-4">Linde ID</p>
        <nav aria-label="Navegación principal" className="flex flex-wrap gap-2 lg:grid">
          {administrator && (
            <NavLink className={navClass} to={adminPaths.apps}>
              <Buildings size={20} aria-hidden="true" /> Apps
            </NavLink>
          )}
          <NavLink className={navClass} to={adminPaths.workspace}>
            Accesos y variables
          </NavLink>
          {administrator && (
            <NavLink className={navClass} to={adminPaths.catalog}>
              Catálogo documental
            </NavLink>
          )}
          <NavLink className={navClass} to={adminPaths.account}>
            <UserCircle size={20} aria-hidden="true" /> Cuenta
          </NavLink>
        </nav>
        <div className="flex flex-wrap items-center justify-between gap-2 lg:mt-auto lg:block lg:space-y-3">
          <p className="font-medium break-words text-sm">{identity.username}</p>
          <p className="badge badge-ghost badge-sm">{identity.environment}</p>
          <button type="button" className={navClass} onClick={() => void logout()}>
            <SignOut size={20} aria-hidden="true" /> Cerrar sesión
          </button>
        </div>
      </aside>
      <div className="min-w-0">
        <main className="p-6 lg:px-12 lg:py-10 max-w-[1440px] mx-auto">
          <p role="status" className="text-primary">
            {message}
          </p>
          <Outlet />
          {identity.apiBaseUrl && (
            <p className="mt-10 text-sm text-base-content/60 break-words">
              API del entorno: {identity.apiBaseUrl}
            </p>
          )}
        </main>
      </div>
    </div>
  );
}
