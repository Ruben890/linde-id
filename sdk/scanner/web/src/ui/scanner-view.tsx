import { ScannerUiLayout } from '../configuration/scanner-ui-options.js';
import { ScannerButton, ScannerButtonContext } from './components/scanner-button.js';
import { subtle } from './styles/view-classes.js';
import { ScannerState } from '../contracts/types.js';
import { ViewStage } from './view-stage.js';
import { ScannerErrorDetails } from './components/scanner-error-details.js';
import type { ScannerUiComponents } from './contracts/ui-components.js';
import type { JSX } from 'react';
import type { LindeIdScanner } from '../scanner/linde-id-scanner.js';
import type { ScannerTexts } from '../configuration/scanner-texts.js';
import { useStepFocus } from './hooks/use-step-focus.js';
import { useScannerView } from './hooks/use-scanner-view.js';
import { ScannerHeader } from './components/scanner-header.js';
import { ScannerProgress } from './components/scanner-progress.js';
import { scannerScreens } from './screens/screen-registry.js';

export function ScannerView({
  scanner,
  texts,
  components,
}: {
  scanner: LindeIdScanner | undefined;
  texts: ScannerTexts;
  components: ScannerUiComponents;
}): JSX.Element {
  const model = useScannerView(scanner, texts);
  const stage = model.showsErrorScreen ? ViewStage.Error : model.stage;
  const region = useStepFocus(stage);
  const Screen = components.screens?.[stage] ?? scannerScreens[stage];
  const Header = components.header ?? ScannerHeader;
  const Progress = components.progress ?? ScannerProgress;
  const embedded = scanner?.ui.layout === ScannerUiLayout.Embedded;
  const canGoBack =
    model.state === ScannerState.Idle &&
    !model.busy &&
    (stage === ViewStage.Welcome ||
      stage === ViewStage.Guide ||
      stage === ViewStage.Document ||
      stage === ViewStage.DocumentNumber);
  return (
    <ScannerButtonContext.Provider value={components.button}>
      <section
        ref={region}
        lang={model.texts.language}
        dir="auto"
        className={
          embedded
            ? 'flex w-full min-w-0 flex-col bg-base-100 text-base-content'
            : 'card mx-auto flex min-h-[660px] w-full max-w-[440px] flex-col overflow-hidden rounded-[var(--scanner-radius)] border border-base-300 bg-base-100 text-base-content max-sm:min-h-dvh max-sm:rounded-none max-sm:border-0'
        }
        aria-label={model.texts.regionLabel}
      >
        {scanner?.ui.showHeader !== false && <Header texts={model.texts} scanner={scanner} />}
        {scanner?.ui.showProgress !== false && <Progress stage={stage} />}
        <Screen
          model={model}
          scanner={scanner}
          passportPhotoControls={components}
          requestNewSession={components.requestNewSession}
        />
        {stage !== ViewStage.Error && model.globalError && model.currentProblem && (
          <ScannerErrorDetails
            problem={model.currentProblem}
            showCode={model.showErrorCode}
            className="alert alert-error mx-6 mb-6 rounded-xl text-xs"
          />
        )}
        {stage !== ViewStage.Error && model.globalError && !model.currentProblem && (
          <div className="alert alert-error mx-6 mb-6 rounded-xl text-xs" role="alert">
            {model.globalError}
          </div>
        )}
        {canGoBack && components.onBackRequested && (
          <div className="px-6 pb-6">
            <ScannerButton type="button" className={subtle} onClick={components.onBackRequested}>
              {model.texts.onboardingBack}
            </ScannerButton>
          </div>
        )}
      </section>
    </ScannerButtonContext.Provider>
  );
}
