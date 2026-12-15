<script setup lang="ts">
import '@linde-id/scanner-web/ui';
import { onBeforeUnmount, onMounted, ref } from 'vue';
import {
  createLindeIdSDK,
  LindeIdMode,
  type LindeIdSdk,
  type LindeIdSdkOptions,
} from '@linde-id/scanner-web';

const props = defineProps<{
  apiBaseUrl: string;
  sessions: LindeIdSdkOptions['sessions'];
  appearance?: LindeIdSdkOptions['appearance'];
  customEntry?: boolean;
}>();
const emit = defineEmits<{ continued: [verificationId: string] }>();
const scannerHost = ref<HTMLDivElement>();
const showForm = ref(false);
const started = ref(false);
const busy = ref(false);
const error = ref('');
const completed = ref<string>();
let sdk: LindeIdSdk | undefined;

onMounted(() => {
  if (!scannerHost.value) return;
  sdk = createLindeIdSDK({
    mode: LindeIdMode.Embedded,
    sessions: props.sessions,
    features: { documentNumberScreen: { enabled: !props.customEntry } },
    ...(props.appearance ? { appearance: props.appearance } : {}),
    configureScanner: (builder) => {
      builder.apiBaseUrl(props.apiBaseUrl);
    },
    events: {
      onCompleted: ({ verificationId }) => {
        completed.value = verificationId;
      },
    },
  });
  sdk.mount(scannerHost.value);
});
onBeforeUnmount(() => sdk?.dispose());

async function begin(event: SubmitEvent) {
  if (!sdk || busy.value || !(event.currentTarget instanceof HTMLFormElement)) return;
  const data = new FormData(event.currentTarget);
  const document = { documentNumber: String(data.get('documentNumber') ?? ''), issuingCountry: 'DO' };
  busy.value = true;
  error.value = '';
  try {
    if (data.get('documentType') === 'pasaporte') await sdk.receivePassport(document);
    else await sdk.receiveDni(document);
    started.value = true;
  } catch {
    error.value = 'Revisa el documento e inténtalo de nuevo.';
  } finally {
    busy.value = false;
  }
}
</script>

<template>
  <h1>Confirma tu identidad</h1>

  <div v-if="!showForm">
    <p>Ten a mano el documento original y busca buena iluminación.</p>
    <button type="button" @click="showForm = true">Iniciar verificación</button>
  </div>
  <form v-if="showForm && customEntry && !started" @submit.prevent="begin">
    <label for="documentType">Tipo de documento</label>
    <select id="documentType" name="documentType">
      <option value="cedula">Cédula dominicana</option>
      <option value="pasaporte">Pasaporte</option>
    </select>
    <label for="documentNumber">Número del documento</label>
    <input id="documentNumber" name="documentNumber" required />
    <button type="submit" :disabled="busy">Empezar verificación</button>
  </form>

  <p role="alert">{{ error }}</p>
  <div ref="scannerHost" v-show="showForm && !completed"></div>
  <div v-if="completed">
    <p role="status">Identidad verificada.</p>
    <button type="button" @click="emit('continued', completed)">Continuar con el alta</button>
  </div>
</template>
