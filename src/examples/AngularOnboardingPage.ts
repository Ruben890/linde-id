import '@linde-id/scanner-web/ui';
import {
  type AfterViewInit,
  Component,
  ElementRef,
  type OnDestroy,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import {
  createLindeIdSDK,
  LindeIdMode,
  type LindeIdSdk,
  type LindeIdSdkOptions,
} from '@linde-id/scanner-web';

@Component({
  selector: 'company-onboarding',
  standalone: true,
  template: `
    <h1>Confirma tu identidad</h1>
    @if (!showForm()) {
      <p>Ten a mano el documento original y busca buena iluminación.</p>
      <button type="button" (click)="showForm.set(true)">Iniciar verificación</button>
    }
    @if (showForm() && customEntry() && !started()) {
      <form (submit)="begin($event)">
        <label for="documentType">Tipo de documento</label>
        <select id="documentType" name="documentType">
          <option value="cedula">Cédula dominicana</option>
          <option value="pasaporte">Pasaporte</option>
        </select>
        <label for="documentNumber">Número del documento</label>
        <input id="documentNumber" name="documentNumber" required />
        <button type="submit" [disabled]="busy()">Empezar verificación</button>
      </form>
    }
    <p role="alert">{{ error() }}</p>
    <div #scannerHost [hidden]="!showForm() || !!completed()"></div>
    @if (completed(); as verificationId) {
      <p role="status">Identidad verificada.</p>
      <button type="button" (click)="continued.emit(verificationId)">Continuar con el alta</button>
    }
  `,
})
export class CompanyOnboarding implements AfterViewInit, OnDestroy {
  readonly apiBaseUrl = input.required<string>();
  readonly sessions = input.required<LindeIdSdkOptions['sessions']>();
  readonly appearance = input<LindeIdSdkOptions['appearance']>();
  readonly customEntry = input(false);
  readonly continued = output<string>();

  protected readonly showForm = signal(false);
  protected readonly started = signal(false);
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly completed = signal<string | undefined>(undefined);
  private readonly scannerHost = viewChild.required<ElementRef<HTMLDivElement>>('scannerHost');
  private sdk?: LindeIdSdk;

  ngAfterViewInit(): void {
    const appearance = this.appearance();
    this.sdk = createLindeIdSDK({
      mode: LindeIdMode.Embedded,
      sessions: this.sessions(),
      features: { documentNumberScreen: { enabled: !this.customEntry() } },
      ...(appearance ? { appearance } : {}),
      configureScanner: (builder) => {
        builder.apiBaseUrl(this.apiBaseUrl());
      },
      events: { onCompleted: ({ verificationId }) => this.completed.set(verificationId) },
    });
    this.sdk.mount(this.scannerHost().nativeElement);
  }

  protected async begin(event: SubmitEvent): Promise<void> {
    event.preventDefault();
    if (!this.sdk || this.busy() || !(event.currentTarget instanceof HTMLFormElement)) return;
    const data = new FormData(event.currentTarget);
    const document = { documentNumber: String(data.get('documentNumber') ?? ''), issuingCountry: 'DO' };
    this.busy.set(true);
    this.error.set('');
    try {
      if (data.get('documentType') === 'pasaporte') await this.sdk.receivePassport(document);
      else await this.sdk.receiveDni(document);
      this.started.set(true);
    } catch {
      this.error.set('Revisa el documento e inténtalo de nuevo.');
    } finally {
      this.busy.set(false);
    }
  }

  ngOnDestroy(): void {
    this.sdk?.dispose();
  }
}
