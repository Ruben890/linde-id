import { generatePath } from 'react-router';

export const adminPaths = {
  apps: '/apps',
  app: '/apps/:id',
  workspace: '/workspace',
  account: '/account',
  catalog: '/document-catalog',
} as const;

export function appPath(id: string): string {
  return generatePath(adminPaths.app, { id: encodeURIComponent(id) });
}
