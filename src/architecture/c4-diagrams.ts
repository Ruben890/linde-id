type Icon = 'amazonwebservices' | 'apachekafka' | 'dotnetcore' | 'postgresql' | 'redis' | 'rust';

interface Boundary {
  name: string;
  x: number;
  y: number;
  width: number;
  height: number;
}

interface Node {
  name: string;
  technology: string;
  x: number;
  y: number;
  icon?: Icon;
}

interface Relationship {
  path: string;
  x: number;
  y: number;
  description: string;
}

export interface C4DiagramDefinition {
  id: string;
  title: string;
  height: number;
  boundaries: Boundary[];
  nodes: Node[];
  relationships: Relationship[];
}

export const technologyIcons: Record<Icon, string> = {
  amazonwebservices: 'amazonwebservices-original-wordmark',
  apachekafka: 'apachekafka-original',
  dotnetcore: 'dotnetcore-original',
  postgresql: 'postgresql-original',
  redis: 'redis-original',
  rust: 'rust-original',
};

export const contextDiagram: C4DiagramDefinition = {
  id: 'contexto',
  title: 'Contexto de Linde ID',
  height: 328,
  boundaries: [
    { name: 'Personas y organización', x: 16, y: 20, width: 218, height: 286 },
    { name: 'Sistema Linde ID', x: 368, y: 107, width: 218, height: 112 },
    { name: 'Sistemas externos', x: 722, y: 20, width: 242, height: 286 },
  ],
  nodes: [
    { name: 'Persona solicitante', technology: 'Navegador Web', x: 38, y: 61 },
    { name: 'Aplicación de la organización', technology: 'Alta del cliente', x: 38, y: 135 },
    { name: 'Operador Admin', technology: 'Acceso privado', x: 38, y: 209 },
    { name: 'Linde ID', technology: 'Verificación de identidad', x: 390, y: 135, icon: 'dotnetcore' },
    {
      name: 'Conector de la organización',
      technology: 'Fuente autorizada',
      x: 756,
      y: 61,
      icon: 'dotnetcore',
    },
    { name: 'AWS', technology: 'S3 y Textract', x: 756, y: 135, icon: 'amazonwebservices' },
    {
      name: 'AWS Rekognition',
      technology: 'Prueba de vida opcional',
      x: 756,
      y: 209,
      icon: 'amazonwebservices',
    },
  ],
  relationships: [
    {
      path: 'M212 90H276V144H390',
      x: 276,
      y: 90,
      description: 'La persona completa la captura y consulta el progreso.',
    },
    {
      path: 'M212 164H390',
      x: 304,
      y: 164,
      description: 'La aplicación de la organización crea la sesión y confirma su resultado.',
    },
    {
      path: 'M212 238H276V184H390',
      x: 276,
      y: 238,
      description: 'El operador administra aplicaciones, políticas y credenciales.',
    },
    {
      path: 'M756 90H666V144H564',
      x: 666,
      y: 90,
      description: 'El conector abre el canal gRPC o REST y entrega atestaciones.',
    },
    {
      path: 'M564 164H756',
      x: 655,
      y: 164,
      description: 'Linde ID usa S3 para las capturas y Textract para el OCR.',
    },
    {
      path: 'M564 184H666V238H756',
      x: 666,
      y: 238,
      description: 'La integración facial ejecuta el reto cuando la política lo exige.',
    },
  ],
};

export const containerDiagram: C4DiagramDefinition = {
  id: 'contenedores',
  title: 'Contenedores y dependencias de Linde ID',
  height: 482,
  boundaries: [
    { name: 'Organización y navegador', x: 16, y: 20, width: 220, height: 435 },
    { name: 'Plataforma Linde ID', x: 353, y: 123, width: 250, height: 231 },
    { name: 'Infraestructura privada', x: 724, y: 20, width: 240, height: 435 },
  ],
  nodes: [
    { name: 'Scanner Web', technology: 'TypeScript · Rust/WASM', x: 38, y: 62, icon: 'rust' },
    { name: 'Aplicación de la organización', technology: 'Backend consumidor', x: 38, y: 156 },
    { name: 'Operador Admin', technology: 'Navegador en red privada', x: 38, y: 250 },
    { name: 'Connector SDK', technology: '.NET · gRPC / REST', x: 38, y: 344, icon: 'dotnetcore' },
    { name: 'API y workers', technology: 'ASP.NET Core', x: 391, y: 170, icon: 'dotnetcore' },
    { name: 'Admin / Organización', technology: 'Frontends con BFF propio', x: 391, y: 276 },
    { name: 'PostgreSQL', technology: 'Sesiones · outbox / inbox', x: 758, y: 62, icon: 'postgresql' },
    { name: 'Apache Kafka', technology: 'Eventos versionados', x: 758, y: 156, icon: 'apachekafka' },
    { name: 'Redis', technology: 'Catálogo ISO', x: 758, y: 250, icon: 'redis' },
    {
      name: 'AWS S3 y Textract',
      technology: 'Capturas privadas · OCR',
      x: 758,
      y: 344,
      icon: 'amazonwebservices',
    },
  ],
  relationships: [
    {
      path: 'M212 91H303V181H391',
      x: 303,
      y: 104,
      description: 'Scanner Web consulta la API y recibe progreso por SSE.',
    },
    {
      path: 'M212 185H266V196H391',
      x: 312,
      y: 196,
      description: 'El backend de la organización crea sesiones y solicita credenciales.',
    },
    {
      path: 'M212 279H302V305H391',
      x: 302,
      y: 305,
      description: 'El operador entra mediante el frontend Admin privado.',
    },
    { path: 'M478 276V228', x: 478, y: 252, description: 'Cada frontend usa su BFF para acceder a la API.' },
    {
      path: 'M212 373H326V213H391',
      x: 326,
      y: 373,
      description: 'El Connector SDK abre su canal saliente hacia la API.',
    },
    {
      path: 'M565 181H645V91H758',
      x: 645,
      y: 91,
      description: 'La API persiste sesiones y el estado operativo en PostgreSQL.',
    },
    {
      path: 'M565 193H681V185H758',
      x: 705,
      y: 185,
      description: 'Los workers publican y consumen eventos en Kafka.',
    },
    { path: 'M565 206H662V279H758', x: 662, y: 279, description: 'El Gateway usa Redis para el catálogo.' },
    {
      path: 'M565 219H633V361H758',
      x: 633,
      y: 361,
      description: 'La API prepara las cargas en S3 y Documents usa Textract.',
    },
    {
      path: 'M212 105H249V426H845V402',
      x: 478,
      y: 426,
      description: 'El navegador sube directamente a S3 con el permiso temporal de la API.',
    },
  ],
};

export const componentDiagram: C4DiagramDefinition = {
  id: 'componentes',
  title: 'Componentes dentro del host API',
  height: 492,
  boundaries: [
    { name: 'Host API · monolito modular .NET', x: 17, y: 20, width: 667, height: 450 },
    { name: 'Dependencias externas', x: 747, y: 20, width: 218, height: 450 },
  ],
  nodes: [
    { name: 'Endpoints y DI', technology: 'ASP.NET Core', x: 38, y: 63, icon: 'dotnetcore' },
    { name: 'Auth', technology: 'Identidad del panel', x: 38, y: 165, icon: 'dotnetcore' },
    { name: 'Company', technology: 'Apps y políticas', x: 38, y: 267, icon: 'dotnetcore' },
    { name: 'Administration', technology: 'Operaciones privadas', x: 38, y: 369, icon: 'dotnetcore' },
    { name: 'Verification', technology: 'Captura · sesión · SSE', x: 274, y: 63, icon: 'dotnetcore' },
    { name: 'Documents', technology: 'OCR · MRZ · perfiles', x: 274, y: 195, icon: 'dotnetcore' },
    { name: 'ConnectorGateway', technology: 'Entrega · cotejo', x: 274, y: 327, icon: 'dotnetcore' },
    { name: 'Outbox y consumidores', technology: 'Servicios hospedados', x: 478, y: 123, icon: 'dotnetcore' },
    { name: 'Adaptadores de imagen', technology: 'Almacenamiento · OCR', x: 478, y: 239, icon: 'dotnetcore' },
    { name: 'PostgreSQL', technology: 'Persistencia · EF Core', x: 769, y: 63, icon: 'postgresql' },
    { name: 'Kafka', technology: 'Eventos de captura', x: 769, y: 147, icon: 'apachekafka' },
    { name: 'AWS S3 y Textract', technology: 'Imágenes · texto', x: 769, y: 251, icon: 'amazonwebservices' },
    { name: 'Redis', technology: 'Catálogo ISO', x: 769, y: 335, icon: 'redis' },
    {
      name: 'Conector de la organización',
      technology: 'gRPC / REST saliente',
      x: 769,
      y: 401,
      icon: 'dotnetcore',
    },
  ],
  relationships: [
    {
      path: 'M212 92H274',
      x: 243,
      y: 92,
      description: 'Los endpoints delegan las sesiones y la captura a Verification.',
    },
    { path: 'M86 121V165', x: 86, y: 144, description: 'Auth resuelve la identidad del operador del panel.' },
    {
      path: 'M38 95H27V296H38',
      x: 27,
      y: 246,
      description: 'Company conserva la organización, sus credenciales y políticas.',
    },
    {
      path: 'M38 105H22V398H38',
      x: 22,
      y: 346,
      description: 'Administration atiende las operaciones privadas del panel.',
    },
    {
      path: 'M448 92H769',
      x: 708,
      y: 92,
      description:
        'Los repositorios de persistencia usan PostgreSQL. Aquí se muestra el camino de Verification.',
    },
    {
      path: 'M421 121V151H478 M478 170H421V195 M652 152H705V176H769',
      x: 707,
      y: 152,
      description:
        'Verification y Documents coordinan capturas y resultados mediante outbox y consumidores de Kafka.',
    },
    {
      path: 'M448 224H461V268H478 M652 268H711V280H769',
      x: 712,
      y: 268,
      description: 'Documents lee la captura privada y obtiene el texto mediante adaptadores.',
    },
    {
      path: 'M361 253V327',
      x: 361,
      y: 289,
      description: 'Documents entrega observaciones al Gateway mediante un puerto local.',
    },
    {
      path: 'M448 356H706V364H769',
      x: 706,
      y: 356,
      description: 'ConnectorGateway usa Redis para el catálogo ISO.',
    },
    {
      path: 'M769 430H692V382H448',
      x: 692,
      y: 430,
      description: 'El conector de la organización abre el canal saliente hacia ConnectorGateway.',
    },
  ],
};
