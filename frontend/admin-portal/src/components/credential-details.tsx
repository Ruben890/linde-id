import { Info } from '@phosphor-icons/react';
import { useState } from 'react';
import { ModalDialog } from './modal-dialog.js';

export enum CredentialDetailsTopic {
  ApiKey = 'apiKey',
  Connector = 'connector',
}

const descriptions = {
  [CredentialDetailsTopic.ApiKey]: {
    title: '¿Cuándo necesito una API key?',
    intro:
      'Cuando tu App quiera abrir el escáner para un cliente, su servidor usa la API key para pedir una sesión de verificación.',
  },
  [CredentialDetailsTopic.Connector]: {
    title: '¿Cuándo necesito un conector?',
    intro:
      'Cuando quieras que tu organización confirme los datos del documento con su propio sistema o con un emisor. El conector hace esa consulta y comunica la respuesta.',
  },
};

export function CredentialDetails({ topic }: { topic: CredentialDetailsTopic }) {
  const [open, setOpen] = useState(false);
  const detail = descriptions[topic];

  const close = () => setOpen(false);

  return (
    <>
      <button
        type="button"
        className="btn btn-ghost"
        onClick={(event) => {
          event.currentTarget.focus();
          setOpen(true);
        }}
      >
        <Info size={18} aria-hidden="true" />
        Más detalles
      </button>
      {open && (
        <ModalDialog title={detail.title} onDismiss={close}>
          <div className="space-y-5">
            <h2 className="text-xl font-semibold">{detail.title}</h2>
            <p>{detail.intro}</p>
            <section className="space-y-2 rounded-xl border border-base-300 p-4 text-sm">
              <h3 className="font-semibold">Ejemplo de una verificación</h3>
              <ol className="list-decimal space-y-3 pl-5">
                <li>
                  <strong>El cliente toca «Verificar mi identidad».</strong> El servidor de tu App usa su API
                  key para obtener una sesión. El cliente abre el escáner y captura el documento.
                </li>
                <li>
                  <strong>La plataforma pide confirmar los datos.</strong> El conector de tu organización usa
                  su propio token para recibir esa solicitud. Consulta la fuente que configuraste y devuelve
                  si los datos coinciden.
                </li>
              </ol>
            </section>
            <button type="button" className="btn btn-primary" onClick={close}>
              Entendido
            </button>
          </div>
        </ModalDialog>
      )}
    </>
  );
}
