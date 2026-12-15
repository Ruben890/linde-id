import {
  CaptureAction,
  CaptureSide,
  ScannerState,
  SessionStatus,
  type Progress,
  type Snapshot,
} from '../contracts/types.js';

export class ScannerMachine {
  state = ScannerState.Idle;
  side = CaptureSide.Front;
  attempt = 1;
  version = 0;
  cursor = 0;
  snapshot: Snapshot | undefined;

  restore(snapshot: Snapshot): void {
    this.snapshot = snapshot;
    this.version = snapshot.version;
    this.attempt = snapshot.attemptNumber;
    if (
      [
        SessionStatus.DocumentRetryRequired,
        SessionStatus.Completed,
        SessionStatus.Rejected,
        SessionStatus.Review,
        SessionStatus.Cancelled,
        SessionStatus.Expired,
      ].includes(snapshot.status)
    ) {
      this.state = ScannerState.Closed;
      return;
    }
    if (
      [
        SessionStatus.FrontProcessing,
        SessionStatus.BackProcessing,
        SessionStatus.DocumentValidating,
        SessionStatus.FaceProcessing,
      ].includes(snapshot.status)
    )
      this.state = ScannerState.Processing;
    if ([SessionStatus.Created, SessionStatus.Waiting, SessionStatus.FrontPending].includes(snapshot.status))
      this.side = CaptureSide.Front;
    if (snapshot.status === SessionStatus.BackPending || snapshot.status === SessionStatus.BackProcessing) {
      this.side = CaptureSide.Back;
    }
    if (snapshot.status === SessionStatus.FacePending || snapshot.status === SessionStatus.FaceProcessing) {
      this.side = CaptureSide.Face;
    }
  }

  apply(event: Progress): boolean {
    if (event.sequence <= this.cursor) {
      return false;
    }
    this.cursor = event.sequence;
    if (event.attemptNumber < this.attempt || event.version < this.version) {
      return false;
    }
    this.attempt = event.attemptNumber;
    this.version = event.version;
    const recapture: Partial<Record<CaptureAction, CaptureSide>> = {
      [CaptureAction.Front]: CaptureSide.Front,
      [CaptureAction.Back]: CaptureSide.Back,
      [CaptureAction.Face]: CaptureSide.Face,
      [CaptureAction.Restart]: CaptureSide.Front,
    };
    const side = recapture[event.action];
    if (side) {
      this.side = side;
      this.state = ScannerState.ActionRequired;
    } else if (event.action === CaptureAction.Review) {
      this.state = ScannerState.Closed;
    } else if (
      ![ScannerState.Capturing, ScannerState.Uploading, ScannerState.Preview, ScannerState.Handoff].includes(
        this.state,
      )
    ) {
      this.state = ScannerState.Processing;
    }
    return true;
  }
}
