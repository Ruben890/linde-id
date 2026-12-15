import { defineConfig, passthroughImageService } from 'astro/config';
import sitemap from '@astrojs/sitemap';
import starlight from '@astrojs/starlight';

const site = process.env.LINDE_DOCS_SITE_URL ? new URL(process.env.LINDE_DOCS_SITE_URL) : undefined;
if (
  site &&
  (site.protocol !== 'https:' || site.username || site.password || site.href !== site.origin + '/')
) {
  throw new Error(
    'LINDE_DOCS_SITE_URL must be the public HTTPS origin without credentials, path, query or fragment.',
  );
}

const base = process.env.LINDE_DOCS_BASE_PATH || '/';
if (
  !/^\/(?:[A-Za-z0-9_.-]+\/)*[A-Za-z0-9_.-]*$/.test(base) ||
  base.split('/').some((segment) => segment === '.' || segment === '..')
) {
  throw new Error('LINDE_DOCS_BASE_PATH must be an absolute URL path.');
}
const basePrefix = base.replace(/\/$/, '');

const redirects = { '/sdk-web/prueba-de-vida/': `${basePrefix}/sdk-web/headless/prueba-de-vida/` };
const locales = { root: { label: 'Español', lang: 'es' }, en: { label: 'English', lang: 'en' } };
const excludedFromSitemap = new Set([...Object.keys(redirects), '/sdk-ui-preview/', '/404/', '/404.html/']);

export default defineConfig({
  ...(site ? { site: site.href } : {}),
  base,
  output: 'static',
  trailingSlash: 'always',
  redirects,
  image: { service: passthroughImageService() },
  integrations: [
    ...(site
      ? [
          sitemap({
            filter: (url) =>
              !excludedFromSitemap.has(new URL(url).pathname.slice(basePrefix.length).replace(/\/?$/, '/')),
            i18n: { defaultLocale: 'root', locales: { root: 'es', en: 'en' } },
          }),
        ]
      : []),
    starlight({
      title: 'Linde ID',
      description: 'Guías de integración para verificación documental y prueba de vida.',
      defaultLocale: 'root',
      routeMiddleware: './src/seo/starlight.ts',
      locales,
      logo: { src: './src/assets/linde-mark.svg', alt: '' },
      favicon: '/linde-mark.svg',
      components: { SiteTitle: './src/components/SiteTitle.astro' },
      customCss: ['./src/styles/brand.css'],
      sidebar: [
        {
          label: 'Primeros pasos',
          translations: { en: 'Getting started' },
          items: [{ autogenerate: { directory: 'inicio' } }],
        },
        {
          label: 'SDK Web',
          items: [
            'sdk-web/modalidades',
            'sdk-web/interfaz',
            'sdk-web/onboarding',
            {
              label: 'Construir un onboarding desde cero',
              translations: { en: 'Build an onboarding flow' },
              items: [
                {
                  slug: 'sdk-web/onboarding-desde-cero',
                  label: 'Guía de inicio',
                  translations: { en: 'Getting started' },
                },
                'sdk-web/standalone',
                'sdk-web/embedded',
                {
                  label: 'Headless',
                  items: [{ autogenerate: { directory: 'sdk-web/headless' } }],
                },
              ],
            },
            'sdk-web/referencia',
          ],
        },
        {
          label: 'Conector .NET',
          translations: { en: '.NET Connector' },
          items: [{ autogenerate: { directory: 'conector' } }],
        },
        {
          label: 'Arquitectura',
          translations: { en: 'Architecture' },
          items: [{ autogenerate: { directory: 'arquitectura' } }],
        },
        {
          label: 'DevOps',
          items: [
            'devops/preparacion',
            'devops/compose',
            'devops/hosts',
            'despliegue/configuracion',
            'devops/versiones-sdk',
          ],
        },
      ],
    }),
  ],
});
