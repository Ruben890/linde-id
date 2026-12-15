import { ErrorScreen } from './error-screen.js';
import { LivenessScreen } from './liveness-screen.js';
import { LoadingScreen } from './loading-screen.js';
import type { ComponentType } from 'react';
import { ViewStage } from '../view-stage.js';
import type { ScannerScreenProps } from '../contracts/screen-props.js';
import { WelcomeScreen } from './welcome-screen.js';
import { DocumentScreen } from './document-screen.js';
import { GuideScreen } from './guide-screen.js';
import { HandoffScreen } from './handoff-screen.js';
import { CameraScreen } from './camera-screen.js';
import { ReviewScreen } from './review-screen.js';
import { ClosedScreen } from './closed-screen.js';
import { DocumentNumberScreen } from './document-number-screen.js';

export const scannerScreens = {
  [ViewStage.Welcome]: WelcomeScreen,
  [ViewStage.Document]: DocumentScreen,
  [ViewStage.DocumentNumber]: DocumentNumberScreen,
  [ViewStage.Guide]: GuideScreen,
  [ViewStage.Handoff]: HandoffScreen,
  [ViewStage.Camera]: CameraScreen,
  [ViewStage.Review]: ReviewScreen,
  [ViewStage.Loading]: LoadingScreen,
  [ViewStage.Liveness]: LivenessScreen,
  [ViewStage.Error]: ErrorScreen,
  [ViewStage.Closed]: ClosedScreen,
} satisfies Record<ViewStage, ComponentType<ScannerScreenProps>>;
