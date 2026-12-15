import '@linde-id/scanner-web/ui';
import { createLindeIdSDK, LindeIdMode, type LindeIdSdkOptions } from '@linde-id/scanner-web';
import { ViewStage, type ScannerButtonProps } from '@linde-id/scanner-web/ui';
import { createElement } from 'react';

const steps = ['Preparación', 'Documento', 'Captura', 'Comprobación', 'Resultado'];
const stepByStage = {
  [ViewStage.Welcome]: 0,
  [ViewStage.Document]: 1,
  [ViewStage.DocumentNumber]: 1,
  [ViewStage.Guide]: 2,
  [ViewStage.Camera]: 2,
  [ViewStage.Review]: 2,
  [ViewStage.Handoff]: 2,
  [ViewStage.Loading]: 3,
  [ViewStage.Liveness]: 3,
  [ViewStage.Closed]: 4,
} as const satisfies Record<Exclude<ViewStage, ViewStage.Error>, number>;

function OnboardingProgress({ stage }: { stage: ViewStage }) {
  if (stage === ViewStage.Error) return null;
  const index = stepByStage[stage];
  const label = steps[index];
  const position = `Paso ${index + 1} de ${steps.length}`;

  return createElement(
    'div',
    { style: { padding: '0.45rem 1.5rem 0.6rem', color: 'var(--scanner-text)' } },
    createElement(
      'div',
      {
        style: { display: 'flex', flexWrap: 'wrap', justifyContent: 'space-between', gap: '0.35rem 0.75rem' },
      },
      createElement('strong', { style: { fontSize: '0.875rem' } }, label),
      createElement('span', { style: { fontSize: '0.8125rem', color: 'var(--scanner-muted)' } }, position),
    ),
    createElement('progress', {
      'aria-label': 'Avance de la verificación',
      'aria-valuetext': `${label}. ${position}`,
      max: steps.length,
      value: index + 1,
      style: {
        display: 'block',
        width: '100%',
        height: '0.4rem',
        marginTop: '0.5rem',
        accentColor: 'var(--scanner-primary)',
      },
    }),
  );
}

function OnboardingButton({ style, ...props }: ScannerButtonProps) {
  return createElement('button', {
    ...props,
    style: { ...style, borderRadius: '999px' },
  });
}

export const onboardingAppearance = {
  localization: { language: 'es' },
  texts: {
    brand: 'Alta de clientes',
    badge: 'Identidad',
    welcomeEyebrow: 'Completa tu registro',
    welcomeTitle: 'Confirma tu identidad',
    welcomeDescription: 'Ten a mano tu cédula o pasaporte. Te guiaremos para verificarlo.',
    begin: 'Empezar verificación',
    documentStep: 'Documento de identidad',
    documentTitle: 'Elige tu documento',
    documentDescription: 'Selecciona la cédula o el pasaporte que tienes a mano.',
    documentNumberTitle: 'Indica el número de tu documento',
    guideStep: 'Antes de tomar la foto',
    guideTitle: 'Prepara tu documento',
    frontTitle: 'Fotografía el frente de tu cédula',
    backTitle: 'Fotografía el reverso de tu cédula',
    passportTitle: 'Fotografía la página de datos de tu pasaporte',
    reviewStep: 'Revisión de la foto',
    reviewTitle: 'Revisa que se lean todos los datos',
    validatingNationalId: 'Estamos comprobando tu cédula',
    validatingPassport: 'Estamos comprobando tu pasaporte',
    faceTitle: 'Toma una foto de tu rostro',
    successTitle: 'Verificación completada',
    successDescription: 'Tu documento fue validado. Puedes seguir con tu registro.',
  },
  theme: {
    primaryColor: '#8FA2B8',
    primaryTextColor: '#182f3c',
    backgroundColor: '#eef3f6',
    surfaceColor: '#fcfdff',
    textColor: '#182f3c',
    mutedColor: '#425b68',
    borderColor: '#cbd9e0',
    softColor: '#e6ecf2',
    frameRadius: 16,
  },
  components: { button: OnboardingButton, progress: OnboardingProgress },
} satisfies NonNullable<LindeIdSdkOptions['appearance']>;

export function mountIdentityStep(
  host: HTMLElement,
  apiBaseUrl: string,
  sessions: LindeIdSdkOptions['sessions'],
  navigate: (path: string) => void,
) {
  const sdk = createLindeIdSDK({
    mode: LindeIdMode.Embedded,
    routing: { enabled: false },
    sessions,
    configureScanner: (builder) => {
      builder.apiBaseUrl(apiBaseUrl);
    },
    appearance: onboardingAppearance,
    events: {
      onBackRequested: () => navigate('/alta/perfil'),
      onCompleted: () => navigate('/alta/confirmacion'),
    },
  });

  sdk.mount(host);
  return () => sdk.dispose();
}
