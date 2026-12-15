import { readdir, readFile, writeFile } from 'node:fs/promises';
import { join } from 'node:path';

import { parse, serialize } from 'parse5';

const base = (process.env.LINDE_DOCS_BASE_PATH ?? '').replace(/\/$/, '');

const urlAttributes = new Set(['href', 'src', 'data-src']);

function prefixUrl(url) {
  if (!url.startsWith('/') || url.startsWith('//') || url === base || url.startsWith(`${base}/`)) {
    return url;
  }
  return `${base}${url}`;
}

function prefixNode(node) {
  for (const attribute of node.attrs ?? []) {
    if (urlAttributes.has(attribute.name)) attribute.value = prefixUrl(attribute.value);
    if (
      node.tagName === 'meta' &&
      attribute.name === 'content' &&
      node.attrs.some(({ name, value }) => name === 'http-equiv' && value.toLowerCase() === 'refresh')
    ) {
      attribute.value = attribute.value.replace(
        /^(\s*\d+\s*;\s*url=)(.*)$/i,
        (_, delay, url) => delay + prefixUrl(url),
      );
    }
  }
  for (const child of node.childNodes ?? []) prefixNode(child);
}

async function rewriteHtml(directory) {
  for (const file of await readdir(directory, { withFileTypes: true })) {
    const path = join(directory, file.name);
    if (file.isDirectory()) {
      await rewriteHtml(path);
    } else if (file.name.endsWith('.html')) {
      const html = parse(await readFile(path, 'utf8'), { scriptingEnabled: false });
      prefixNode(html);
      await writeFile(path, serialize(html));
    }
  }
}

if (base) await rewriteHtml('dist');
