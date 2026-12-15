export enum CompanySection {
  Overview = 'overview',
  Credentials = 'credentials',
  Access = 'access',
  Connectors = 'connectors',
  Documents = 'documents',
}

export const companySections = [
  { value: CompanySection.Overview, label: 'Resumen' },
  { value: CompanySection.Credentials, label: 'API keys' },
  { value: CompanySection.Access, label: 'Accesos' },
  { value: CompanySection.Connectors, label: 'Conectores' },
  { value: CompanySection.Documents, label: 'Documentos permitidos' },
] as const;

export enum AccessAction {
  List = 'list',
  Create = 'create',
  Reset = 'reset',
}
