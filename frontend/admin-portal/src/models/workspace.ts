import { z } from 'zod/mini';
import { schemaDecoder } from '../api/decoding/schema-decoder.js';
import { DeploymentEnvironment } from './contracts.js';

export enum WorkspaceSection {
  Variables = 'Variables',
  Access = 'Accesos',
  Users = 'Usuarios',
  Roles = 'Roles',
  Environments = 'Entornos',
}

export interface WorkspaceGrantInput {
  userId: string;
  roleId: string;
  appId: string;
  environmentId: string | null;
}

export enum WorkspacePermission {
  ListVariables = 1,
  WriteVariables = 2,
  ViewVariableValue = 4,
  CopyVariableValue = 8,
}

export const workspaceActions = [
  { permission: WorkspacePermission.ListVariables, label: 'Listar nombres' },
  { permission: WorkspacePermission.WriteVariables, label: 'Crear o actualizar valores' },
  { permission: WorkspacePermission.ViewVariableValue, label: 'Mostrar valores' },
  { permission: WorkspacePermission.CopyVariableValue, label: 'Copiar valores' },
];

const environment = z.object({
  id: z.string(),
  appId: z.string(),
  name: z.string(),
  environment: z.enum(DeploymentEnvironment),
});

export type WorkspaceEnvironment = z.infer<typeof environment>;

export const decodeWorkspace = schemaDecoder(
  z.object({ companyName: z.string(), environments: z.array(environment) }),
);

export const decodeWorkspaceManagement = schemaDecoder(
  z.object({
    users: z.array(z.object({ id: z.string(), username: z.string() })),
    roles: z.array(
      z.object({
        id: z.string(),
        name: z.string(),
        permissions: z.number(),
        defaultEnvironment: z._default(z.nullable(z.enum(DeploymentEnvironment)), null),
      }),
    ),
    grants: z.array(z.object({ userId: z.string(), environmentId: z.string(), roleId: z.string() })),
  }),
);

export const decodeWorkspaceId = schemaDecoder(z.string());
export const decodeWorkspacePermissions = schemaDecoder(z.number());
export const decodeWorkspaceVariables = schemaDecoder(z.array(z.string()));
