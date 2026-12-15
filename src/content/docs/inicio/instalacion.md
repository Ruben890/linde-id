---
title: Instalar con Docker Compose
description: Despliega Linde ID con Admin, BFF, Nginx y la API. Usa dependencias existentes o levanta las incluidas.
sidebar:
  order: 2
---

## Elegir el despliegue

- [Servicios externos](/devops/compose/#servicios-externos) levanta frontend Admin, Nginx, BFF y host API. Configura las conexiones a tus servicios PostgreSQL, Kafka y Redis.
- [Servicios incluidos](/devops/compose/#servicios-incluidos) agrega PostgreSQL, Kafka, inicialización de topics y Redis en la misma red Docker.

En ambas variantes, la API utiliza un bucket privado de Amazon S3. Prepara el esquema SQL aprobado, la identidad
AWS del host, el certificado HTTPS y los secretos del entorno. Consulta
[Preparar el entorno DevOps](/devops/preparacion/) para clonar el proyecto y configurar S3.
