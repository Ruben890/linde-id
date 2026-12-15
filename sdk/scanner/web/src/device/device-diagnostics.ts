import UAParser from 'ua-parser-js';

export const scannerDeviceHeader = 'X-Scanner-Device';

interface UaHints {
  platform?: string;
  getHighEntropyValues?(hints: string[]): Promise<{ model?: string }>;
}

type BrowserSignals = Pick<Navigator, 'userAgent'> & { userAgentData?: UaHints };
const hintBudgetMs = 150;
const unknown = 'unknown';

export async function readDeviceHeader(browser: BrowserSignals | undefined): Promise<string | undefined> {
  if (!browser) return undefined;

  const { userAgent, userAgentData } = browser;
  const parsed = new UAParser(userAgent.slice(0, 500)).getResult();
  const platform = userAgentData?.platform || parsed.os.name;
  const hintedModel = await readModel(userAgentData);
  const hintedDevice = hintedModel
    ? new UAParser(`Mozilla/5.0 (Linux; ${platformLabel(platform)}; ${hintedModel})`).getDevice()
    : undefined;

  const vendor = label(hintedDevice?.vendor ?? parsed.device.vendor, 24);
  return [
    label(platform, 24),
    vendor === 'generic' ? unknown : vendor,
    label(hintedModel ?? parsed.device.model, 30),
  ].join(';');
}

async function readModel(hints?: UaHints): Promise<string | undefined> {
  if (!hints?.getHighEntropyValues) return undefined;

  let clearBudget: (() => void) | undefined;
  try {
    const model = await Promise.race([
      hints.getHighEntropyValues(['model']).then((result) => result.model?.trim()),
      new Promise<undefined>((resolve) => {
        const timer = setTimeout(resolve, hintBudgetMs);
        clearBudget = () => clearTimeout(timer);
      }),
    ]);
    return model && /^[A-Za-z0-9][A-Za-z0-9 ._-]{1,47}$/.test(model) ? model : undefined;
  } catch {
    return undefined;
  } finally {
    clearBudget?.();
  }
}

function platformLabel(value?: string): string {
  return value && /^[A-Za-z][A-Za-z0-9 ._-]{0,23}$/.test(value) ? value : unknown;
}

function label(value: string | undefined, maximumLength: number): string {
  const normalized = value
    ?.trim()
    .toLowerCase()
    .replace(/[ ._]+/g, '-');
  if (!normalized || normalized.length < 2 || normalized.length > maximumLength) return unknown;

  return /^[a-z0-9]+(?:-[a-z0-9]+)*$/.test(normalized) ? normalized : unknown;
}
