import {
  createContext,
  useContext,
  type ComponentPropsWithoutRef,
  type ComponentType,
  type JSX,
} from 'react';

/** Propiedades de un botón nativo del SDK, incluidos texto, tipo, acción y estado deshabilitado. */
export type ScannerButtonProps = ComponentPropsWithoutRef<'button'>;

export const ScannerButtonContext = createContext<ComponentType<ScannerButtonProps> | undefined>(undefined);

/** Renderiza un botón del SDK con el componente de la empresa cuando está configurado. */
export function ScannerButton(props: ScannerButtonProps): JSX.Element {
  const Button = useContext(ScannerButtonContext);
  return Button ? <Button {...props} /> : <button {...props} />;
}
