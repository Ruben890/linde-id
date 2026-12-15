import { defineRouteMiddleware } from '@astrojs/starlight/route-data';

export const onRequest = defineRouteMiddleware(({ locals, site, url }) => {
  const { entry, head, lang, siteTitle, isFallback } = locals.starlightRoute;
  const base = import.meta.env.BASE_URL.replace(/\/$/, '');
  const isNotFound = entry.id === '404' || /^\/404(?:\.html|\/)?$/.test(url.pathname.slice(base.length));
  if (isNotFound) {
    locals.starlightRoute.head = head.filter(
      ({ tag, attrs }) => tag !== 'link' || (attrs?.rel !== 'canonical' && attrs?.rel !== 'alternate'),
    );
  }
  if (!site || isFallback || isNotFound) {
    locals.starlightRoute.head.push({ tag: 'meta', attrs: { name: 'robots', content: 'noindex' } });
    return;
  }

  const canonical = head.find(({ tag, attrs }) => tag === 'link' && attrs?.rel === 'canonical')?.attrs?.href;
  if (typeof canonical !== 'string') return;

  const home = new URL(`${base}/`, site);
  const image = new URL('linde-id-documentacion.png', home).href;
  const imageAlt = 'Linde ID · Documentación de integración';
  const localeHome = new URL(lang === 'en' ? 'en/' : './', home).href;
  const isHome = canonical === localeHome;
  const openGraphType = head.find(({ attrs }) => attrs?.property === 'og:type');
  if (isHome && openGraphType?.attrs) openGraphType.attrs.content = 'website';

  head.push(
    { tag: 'meta', attrs: { name: 'robots', content: 'max-image-preview:large' } },
    { tag: 'meta', attrs: { property: 'og:image', content: image } },
    { tag: 'meta', attrs: { property: 'og:image:width', content: '1200' } },
    { tag: 'meta', attrs: { property: 'og:image:height', content: '630' } },
    { tag: 'meta', attrs: { property: 'og:image:alt', content: imageAlt } },
    { tag: 'meta', attrs: { name: 'twitter:image', content: image } },
    { tag: 'meta', attrs: { name: 'twitter:image:alt', content: imageAlt } },
  );

  const websiteId = new URL('#website', home).href;
  const website = {
    '@type': 'WebSite',
    '@id': websiteId,
    name: siteTitle,
    url: home.href,
    inLanguage: lang,
  };
  const article = {
    '@type': 'TechArticle',
    headline: entry.data.title,
    description: entry.data.description,
    mainEntityOfPage: canonical,
    url: canonical,
    inLanguage: lang,
    isPartOf: { '@id': websiteId },
  };
  const breadcrumbs = {
    '@type': 'BreadcrumbList',
    itemListElement: [
      {
        '@type': 'ListItem',
        position: 1,
        name: lang === 'en' ? 'Linde ID documentation' : 'Documentación de Linde ID',
        item: localeHome,
      },
      { '@type': 'ListItem', position: 2, name: entry.data.title, item: canonical },
    ],
  };
  const structuredData = {
    '@context': 'https://schema.org',
    '@graph': isHome ? [website] : [website, article, breadcrumbs],
  };
  head.push({
    tag: 'script',
    attrs: { type: 'application/ld+json' },
    content: JSON.stringify(structuredData).replace(/</g, '\\u003c'),
  });
});
