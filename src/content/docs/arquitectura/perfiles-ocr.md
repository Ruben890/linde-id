---
title: Perfiles OCR
description: Entiende cómo Linde ID selecciona perfiles OCR, lee la zona MRZ y aplica reglas por país y tipo de documento.
sidebar:
  order: 2
---

El OCR convierte el texto de la imagen en datos que el sistema puede leer. Un **perfil OCR** interpreta ese texto según el formato de un documento o de una edición concreta. Por ejemplo, reconoce dónde aparece el número o cómo se escribe una fecha.

## Cómo funciona el motor genérico

El motor recibe la imagen y obtiene texto y posiciones de las líneas. El intérprete evalúa los perfiles registrados y devuelve los campos normalizados cuando obtiene una interpretación válida y sin ambigüedad. Las reglas de etiquetas, layout y fechas de un país viven en su perfil. El motor común puede reutilizarse aunque los documentos tengan diseños distintos.

La **MRZ** es la zona de lectura mecánica de algunos documentos. Su parser común conserva la comprobación de dígitos de control. Leer texto o una MRZ aporta datos para las verificaciones posteriores, como la comparación entre caras y, cuando corresponde, contra la fuente de la organización.

## Cómo añadir un perfil

1. **Define el alcance.** Identifica país, tipo, edición, caras y campos esperados. Usa muestras sintéticas o material de prueba autorizado.
2. **Elige el contrato.** Usa `IDocumentTextProfile` para interpretar texto impreso y `ISpatialPrintedProfile` cuando necesites utilizar posiciones de líneas y comprobar consistencia. Los perfiles impresos viven en `Documents.Infrastructure/Ocr/Profiles/`. Usa `IMrzNationalIdProfile` o `IMrzPassportProfile` para las reglas específicas de una MRZ. Sus implementaciones viven en `Documents.Infrastructure/Mrz/Profiles/`.
3. **Implementa las reglas del documento.** Devuelve un `ExtractedDocument` con los campos normalizados. Si el texto o el diseño no aportan evidencia suficiente, conserva el resultado de lectura insuficiente del contrato. Toma el perfil dominicano como referencia para ver cómo se aíslan las reglas impresas y espaciales.
4. **Regístralo en la composición del módulo Documents.** Registra los perfiles de texto y MRZ en `DocumentTextProfileRegistration`. Registra los perfiles espaciales y las reglas de región que correspondan en `DocumentOcrRegistration`. El motor recibe esas implementaciones por inyección de dependencias.
5. **Prueba el perfil antes de habilitarlo.** Cubre el diseño esperado, texto incompleto, otro documento parecido, resultados ambiguos y discrepancias entre caras. Si usa MRZ, prueba también líneas cortadas y un dígito de control incorrecto. Confirma qué ofrece el catálogo antes de anunciar soporte.

Si solo cambia el texto o su posición, empieza por el perfil del backend. Revisa el SDK Web si el usuario necesita otra guía de captura y el motor Rust si cambia la geometría o la calidad necesaria para recortar la imagen.

[Documentos compatibles](/inicio/documentos/) · [Arquitectura de la plataforma](/arquitectura/sistema/)
