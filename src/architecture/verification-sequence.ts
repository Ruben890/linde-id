export const participants = [
  { id: 'company', name: 'Organización', detail: 'Backend del alta' },
  { id: 'scanner', name: 'Scanner Web', detail: 'Navegador del usuario' },
  { id: 'api', name: 'API Linde ID', detail: 'Sesión y Gateway' },
  { id: 's3', name: 'AWS S3', detail: 'Capturas privadas' },
  { id: 'workers', name: 'Workers .NET', detail: 'Dentro del host API' },
  { id: 'kafka', name: 'Kafka', detail: 'Eventos operativos' },
  { id: 'ocr', name: 'AWS Textract', detail: 'Lectura de imagen' },
  { id: 'issuer', name: 'Conector de la organización', detail: 'Fuente autorizada' },
  { id: 'face', name: 'AWS Rekognition', detail: 'Prueba de vida opcional' },
] as const;

export type Participant = (typeof participants)[number]['id'];

interface Message {
  from: Participant;
  to: Participant;
  label: string;
  response?: boolean;
}

interface Stage {
  title: string;
  messages: Message[];
}

export const verificationStages: Stage[] = [
  {
    title: 'Abrir el intento y capturar el documento',
    messages: [
      { from: 'company', to: 'api', label: 'Crea el intento y solicita la credencial' },
      { from: 'api', to: 'company', label: 'Credencial temporal', response: true },
      { from: 'company', to: 'scanner', label: 'Entrega la credencial' },
      { from: 'scanner', to: 'api', label: 'Autoriza la carga' },
      { from: 'api', to: 'scanner', label: 'URL y permiso temporal', response: true },
      { from: 'scanner', to: 's3', label: 'Sube la imagen directamente' },
    ],
  },
  {
    title: 'Ingestar y leer la captura',
    messages: [
      { from: 's3', to: 'api', label: 'Avisa la carga vía puente' },
      { from: 'api', to: 'workers', label: 'Notificación pendiente en PostgreSQL' },
      { from: 'workers', to: 's3', label: 'Verifica y guarda una copia inmutable' },
      { from: 'workers', to: 'kafka', label: 'Publica captura vía outbox' },
      { from: 'kafka', to: 'workers', label: 'Activa calidad y OCR', response: true },
      { from: 'workers', to: 'ocr', label: 'Solicita texto y geometría' },
      { from: 'ocr', to: 'workers', label: 'Devuelve evidencia de lectura', response: true },
    ],
  },
  {
    title: 'Cotejar el documento y decidir si avanza',
    messages: [
      { from: 'workers', to: 'api', label: 'Entrega evidencia revisada al Gateway' },
      { from: 'api', to: 'issuer', label: 'Envía observación si requiere consulta' },
      { from: 'issuer', to: 'api', label: 'Atestación de la fuente autorizada', response: true },
      { from: 'workers', to: 'kafka', label: 'Publica decisión documental' },
      { from: 'kafka', to: 'workers', label: 'Entrega decisión a Verification', response: true },
      { from: 'api', to: 'scanner', label: 'SSE · avanza, recaptura o rechaza', response: true },
    ],
  },
  {
    title: 'Completar los controles requeridos y confirmar el alta',
    messages: [
      { from: 'scanner', to: 'face', label: 'Si aplica, realiza el reto de prueba de vida' },
      { from: 'face', to: 'api', label: 'La integración entrega el resultado facial autorizado' },
      { from: 'api', to: 'scanner', label: 'SSE · informa estado final', response: true },
      { from: 'company', to: 'api', label: 'Consulta el resultado definitivo' },
      { from: 'api', to: 'company', label: 'Estado autorizado del intento', response: true },
    ],
  },
];
