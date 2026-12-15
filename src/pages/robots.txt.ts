import type { APIRoute } from 'astro';

export const GET: APIRoute = ({ site }) => {
  const directives = ['User-agent: *', 'Allow: /'];
  if (site)
    directives.push(
      '',
      `Sitemap: ${new URL(`${import.meta.env.BASE_URL.replace(/\/$/, '')}/sitemap-index.xml`, site).href}`,
    );

  return new Response(directives.join('\n') + '\n', {
    headers: { 'Content-Type': 'text/plain; charset=utf-8' },
  });
};
