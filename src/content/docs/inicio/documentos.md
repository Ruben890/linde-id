---
title: Documentos compatibles y cómo se leen
description: Consulta qué cédulas y pasaportes admite Linde ID, qué lados se capturan y cómo se leen sus campos y la zona MRZ.
sidebar:
  order: 3
---

**OCR** significa reconocimiento óptico de caracteres. En esta app, el OCR lee letras, números y fechas de una imagen del documento. El resultado ayuda a extraer los datos y comprobar que coinciden con lo declarado y, cuando corresponda, con la fuente que consulta la organización.

**MRZ** significa zona de lectura mecánica. Son las líneas impresas con letras, números y signos `<`. En una cédula suelen estar en el reverso y en un pasaporte, al pie de la página de datos. El **checksum** es un dígito de control que permite detectar si algunos caracteres se leyeron mal. Una lectura que pasa ese cálculo todavía puede requerir las demás verificaciones del flujo.

## Qué documentos usar hoy

| Documento                                           | Qué se pide                                                                                                                                                  | Qué comprueba la plataforma                                                                                                                                                       |
| --------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------ | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| **Cédula dominicana**, diseños de 2014 y 2026       | Foto del frente y foto del reverso. El escáner ayuda a elegir el momento de captura.                                                                         | Datos del frente y lectura de las tres líneas del reverso cuando están presentes. El backend tiene reglas para distinguir estos diseños si la imagen ofrece evidencia suficiente. |
| **Pasaporte dominicano** con MRZ de formato **TD3** | Una foto de la página donde están el retrato, los datos y las dos líneas de abajo. Puedes tomarla con la cámara del teléfono o elegir un archivo JPEG o PNG. | Las dos líneas de 44 caracteres, sus dígitos de control y el código del país emisor. El perfil dominicano usa el código `DOM`.                                                    |

**TD3** es el formato de dos líneas que usan muchos pasaportes. El estándar ayuda a leer datos que comparten distintos países. El parser también tiene un perfil para DNI español, pero tener un parser o compartir el formato TD3 no implica que esos documentos estén habilitados, ni que se hayan probado con el flujo completo de la demo. La disponibilidad depende de la política de la app, el perfil del país y las pruebas de integración correspondientes.

## Cómo tomar una foto útil

- **Cédula:** usa el documento original. Procura luz uniforme y mantén enteros el borde y el texto de ambas caras.
- **Pasaporte:** abre el documento y fotografía desde arriba. La página de datos puede aparecer junto a la otra página, siempre que se vean completas las dos líneas inferiores, con buen contraste y sin dedos encima.
- **Prueba de vida:** mira hacia la cámara y sigue la indicación de distancia. El backend compara la captura de la persona con el retrato de la cédula o el pasaporte que se verificó.

Si aparece un error de lectura, el usuario puede corregir la foto y volver a intentar. Si el resultado está procesándose, espera el estado de la sesión. [Ver las pantallas de prueba de vida](/sdk-web/headless/prueba-de-vida/) · [Añadir soporte para un documento](/arquitectura/perfiles-ocr/)
