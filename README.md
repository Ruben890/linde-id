# Portal de documentación de Linde ID

Consulta las guías de integración en [español](https://ruben890.github.io/linde-id/) o
[inglés](https://ruben890.github.io/linde-id/en/).

La rama `portal-doc` contiene el sitio de Astro y el paquete de Scanner Web que necesitan las
vistas previas. El código de la aplicación está en [main](https://github.com/Ruben890/linde-id/tree/main).

## Levantar con Docker

```sh
docker build -t linde-id-docs:local .
docker run --rm -p 127.0.0.1:5280:80 linde-id-docs:local
```

Abre [http://127.0.0.1:5280/](http://127.0.0.1:5280/). Para indexar un sitio en un dominio propio,
agrega `--build-arg LINDE_DOCS_SITE_URL=https://docs.example.com` al comando de compilación.

## Compilar sin Docker

Usa Node 22.13 o posterior dentro de la rama 22 y pnpm 11.1.1.

```sh
pnpm install --frozen-lockfile
pnpm build
pnpm preview
```

El sitio estático queda en `dist/`.

## Publicar en GitHub Pages

Cada push a `portal-doc` ejecuta [docs-pages.yaml](.github/workflows/docs-pages.yaml).
El flujo obtiene el origen HTTPS y la ruta base de Pages, compila el portal y publica únicamente
`dist/`. En este repositorio la ruta base es `/linde-id`.

Para configurar otro repositorio, selecciona **Settings → Pages → GitHub Actions** y permite que
`portal-doc` despliegue en el entorno `github-pages`. El flujo usa los permisos temporales de Actions.

## Actualizar Scanner Web

El paquete `public/downloads/linde-id-scanner-web-2.0.0.tgz` permite compilar desde un clon limpio.
Para sustituirlo, actualiza la ruta permitida en `.gitignore`, la dependencia local en `package.json`
y las versiones en `src/content-data/sdk-versions.json`. Regenera `pnpm-lock.yaml` con `pnpm install`
y verifica el nuevo paquete con `pnpm install --frozen-lockfile` y `pnpm build` antes de subirlo.
