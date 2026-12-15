export enum Role {
  Administrator = 'SystemAdministrator',
  Reader = 'TenantReader',
  Member = 'CompanyMember',
}
export enum Action {
  CreateTenant = 'CreateTenant',
  RotateKey = 'RotateKey',
  RevokeKey = 'RevokeKey',
  SuspendTenant = 'SuspendTenant',
  EnableTenant = 'EnableTenant',
  SetSessionLifetime = 'SetSessionLifetime',
  CreateReader = 'CreateReader',
  ResetReaderPassword = 'ResetReaderPassword',
  IssueApiKey = 'IssueApiKey',
}
export enum DeploymentEnvironment {
  Development = 'Development',
  QA = 'QA',
  Production = 'Production',
}

export interface Identity {
  username: string;
  role: Role;
  tenantId: string | null;
  environment: DeploymentEnvironment;
  apiBaseUrl: string;
}
export interface Tenant {
  id: string;
  appId?: string | undefined;
  environment?: DeploymentEnvironment | undefined;
  name: string;
  address?: string | null;
  website?: string | null;
  rnc?: string | null;
  isEnabled: boolean;
  sessionMinutes: number;
  activeCredentials: number;
}
export interface TenantPage {
  items: Tenant[];
  total: number;
  page: number;
  pageSize: number;
}
export interface Credential {
  id: string;
  scopes: string;
  expiresAt: string;
  revoked: boolean;
  environment: DeploymentEnvironment;
  canCopy: boolean;
}
export interface Command {
  action: Action;
  tenantId?: string;
  credentialId?: string;
  name?: string;
  address?: string | null;
  website?: string | null;
  rnc?: string | null;
  sessionMinutes?: number;
  keyDays?: number;
  environment?: DeploymentEnvironment;
  username?: string;
  password?: string;
  accountId?: string;
}
export interface Receipt {
  tenantId: string;
  credentialId: string | null;
  accountId: string | null;
}

export enum CredentialScope {
  AllVerifications = 'AllVerifications',
}
