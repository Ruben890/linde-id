---
title: Headless examples by screen
description: Implement each step of a Linde ID verification with your own screens.
sidebar:
  order: 1
---

Your application controls the screens and navigation. The SDK handles the session, browser camera,
quality checks, uploads, and events. Configure an authorized [session provider](/en/conector/backend-scanner/)
before building the first screen.

| Step                                  | Guide                                                                                                                                    |
| ------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------- |
| Configure the SDK, feedback and video | [Headless setup](/en/sdk-web/headless/configuracion/)                                                                                    |
| Check camera compatibility            | [Camera compatibility](/en/sdk-web/headless/compatibilidad-camara/)                                                                      |
| Start an attempt                      | [Document entry](/en/sdk-web/headless/documento/)                                                                                        |
| Capture and check the national ID     | [Front](/en/sdk-web/headless/cedula-frente/), [Review](/en/sdk-web/headless/revisar-foto/), [Back](/en/sdk-web/headless/cedula-reverso/) |
| Capture a passport                    | [Passport data page](/en/sdk-web/headless/pasaporte/)                                                                                    |
| Move an attempt to a phone            | [QR handoff](/en/sdk-web/headless/qr/)                                                                                                   |
| Present the document decision         | [Validation and recapture](/en/sdk-web/headless/validacion/)                                                                             |
| Integrate face verification           | [Custom liveness](/en/sdk-web/headless/prueba-de-vida/)                                                                                  |
| Complete or recover the attempt       | [Result and recovery](/en/sdk-web/headless/resultado/)                                                                                   |

The [complete React example](/en/sdk-web/headless/flujo-completo/) shows how these screens fit together.
