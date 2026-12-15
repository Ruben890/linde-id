import { BrowserRouter } from 'react-router';
import type { AdminClient } from '../api/admin-client.js';
import { AdminRoutes } from '../configuration/admin-routes.js';

export function App({ client }: { client: AdminClient }) {
  return (
    <BrowserRouter basename={import.meta.env.BASE_URL}>
      <AdminRoutes client={client} />
    </BrowserRouter>
  );
}
