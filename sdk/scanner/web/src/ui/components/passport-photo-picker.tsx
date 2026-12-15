import { useId, type ChangeEvent, type JSX } from 'react';
import type { ScannerViewModel } from '../scanner-view-model.js';
import type { ScannerScreenProps } from '../contracts/screen-props.js';
import { passportPhotoAccept } from '../../configuration/passport-photo.js';
import { ScannerPassportPhotoButton } from './scanner-passport-photo-button.js';

export function PassportPhotoPicker({
  model,
  controls,
}: {
  model: ScannerViewModel;
  controls?: ScannerScreenProps['passportPhotoControls'];
}): JSX.Element {
  const id = useId();
  const helpId = `${id}-help`;
  const sizeId = `${id}-size`;
  const TakePhoto = controls?.passportTakePhoto ?? ScannerPassportPhotoButton;
  const UploadPhoto = controls?.passportUploadPhoto ?? ScannerPassportPhotoButton;

  function choosePhoto(event: ChangeEvent<HTMLInputElement>): void {
    const photo = event.currentTarget.files?.[0];
    event.currentTarget.value = '';
    if (photo) void model.uploadPassportPhoto(photo);
  }

  return (
    <fieldset disabled={model.busy} className="grid gap-2">
      <legend className="sr-only">{model.texts.passportPageLabel}</legend>
      <div className="grid grid-cols-2 gap-2">
        <input
          id={`${id}-camera`}
          name="passportCameraPhoto"
          type="file"
          accept={passportPhotoAccept}
          capture="environment"
          aria-describedby={`${helpId} ${sizeId}`}
          className="peer/camera sr-only"
          onChange={choosePhoto}
        />
        <TakePhoto
          htmlFor={`${id}-camera`}
          className="btn btn-primary min-h-12 peer-focus-visible/camera:outline-2 peer-disabled/camera:opacity-60"
        >
          {model.texts.passportTakePhoto}
        </TakePhoto>
        <input
          id={`${id}-file`}
          name="passportPhoto"
          type="file"
          accept={passportPhotoAccept}
          aria-describedby={`${helpId} ${sizeId}`}
          className="peer/file sr-only"
          onChange={choosePhoto}
        />
        <UploadPhoto
          htmlFor={`${id}-file`}
          className="btn btn-outline min-h-12 peer-focus-visible/file:outline-2 peer-disabled/file:opacity-60"
        >
          {model.texts.passportUploadPhoto}
        </UploadPhoto>
      </div>
      <p id={helpId} role="status" className="text-center text-sm">
        {model.busy ? model.texts.preparingPhoto : model.passportPhotoMessage}
      </p>
      <p id={sizeId} className="text-center text-sm">
        {model.passportPhotoSizeHint}
      </p>
    </fieldset>
  );
}
