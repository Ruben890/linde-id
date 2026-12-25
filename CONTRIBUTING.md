# Contribuir a Linde ID

Aceptamos correcciones, documentación, mejoras de accesibilidad y nuevas funciones en español o inglés.
Lee el [código de conducta](CODE_OF_CONDUCT.md). Envía vulnerabilidades por el [canal privado](SECURITY.md).

## Del problema al pull request

1. Busca duplicados en [Issues](https://github.com/Ruben890/linde-id/issues). Para cambios de contrato,
   dependencias nuevas o migraciones, acuerda primero el alcance en una propuesta.
2. Crea un fork, clónalo y abre una rama desde `main`, por ejemplo `git switch -c fix/scanner-focus`.
3. Usa exclusivamente datos sintéticos. Reproduce el problema, implementa el cambio y documenta cómo verificarlo.
4. Abre un PR hacia `main` con un solo objetivo. Usa un título como `fix(scanner): recuperar el foco al cancelar`.
   Separa refactorizaciones independientes. Vincula el issue con `Closes #123` solo si queda resuelto.
5. Responde a los comentarios y actualiza la misma rama. El mantenedor revisa el último cambio, comprueba
   los resultados y resuelve las conversaciones antes de integrar. Usa un borrador si faltan pruebas.

Aporta solo material que puedas distribuir bajo la [licencia MIT](LICENSE). Conserva avisos de terceros.

## Reglas de código

- Aplica SOLID. Separa responsabilidades, escenarios de prueba y datos compartidos. Deja una línea en blanco
  entre métodos. Elimina imports sin uso y evita cambios de formato ajenos al objetivo.
- En C# usa cuatro espacios y llaves Allman. Separa transporte, aplicación, dominio e infraestructura.
  Valida permisos y organización en el servidor. Prueba tanto acceso permitido como denegado.
- Usa enums o constantes tipadas para estados. Traduce valores externos en adaptadores y conserva los valores
  serializados. Evita ternarios anidados. Explica cualquier ruptura de compatibilidad y su migración.
- En TypeScript usa tipos estrictos. En React separa efectos y coordinación en hooks y mantén las vistas
  centradas en la presentación. Usa Prettier con la configuración del repositorio y pnpm con el lockfile.
- En Rust usa rustfmt. Documenta las invariantes de cualquier bloque `unsafe`.
- Nunca incluyas documentos reales, biometría, tokens, archivos de entorno ni registros sensibles.
  Revisa también mensajes de error, telemetría y capturas. Para cambios de SDK actualiza la versión
  correspondiente según SemVer y documenta el cambio para los integradores.

## Comprobaciones desde la raíz

Ejecuta las filas aplicables. Usa el SDK de `global.json`, Node 22 desde 22.13 y pnpm 11.1.1 para la web.
Instala las dependencias web con `pnpm install --frozen-lockfile`.

| Área          | Comandos                                                                                                           |
| ------------- | ------------------------------------------------------------------------------------------------------------------ |
| Backend       | `dotnet build backend/LindeId.sln -c Release` y `dotnet format whitespace backend/LindeId.sln --verify-no-changes` |
| Admin         | `pnpm --filter @linde-id/admin-portal typecheck` y `pnpm admin:build`                                              |
| Scanner Web   | `pnpm scanner:web:build` con la cadena Rust/WASM de `sdk/scanner/rust-toolchain.toml`                              |
| Core          | Desde `sdk/scanner/core`, ejecuta `cargo fmt --check` y `cargo test --locked`                                      |
| Documentación | Abre los enlaces y comprueba el Markdown renderizado                                                               |

Añade una prueba de regresión para cada corrección o describe pasos manuales reproducibles si falta
infraestructura de pruebas. Incluye resultados reales, limitaciones y plan de reversión cuando aplique.
