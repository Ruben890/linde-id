---
title: Install with Docker Compose
description: Deploy the Linde ID API, Admin frontend, BFF, and Nginx with external or bundled data services.
sidebar:
  order: 2
---

## Choose a deployment

- [External services](/en/devops/compose/#external-services) starts the Admin frontend, Nginx, BFF, and API host. Configure connections to your PostgreSQL, Kafka and Redis services.
- [Bundled services](/en/devops/compose/#bundled-services) adds PostgreSQL, Kafka, topic initialization, and Redis on the same Docker network.

Both deployments use a private Amazon S3 bucket. Prepare the approved SQL schema, AWS workload identity,
HTTPS certificates, and runtime secrets. See [Prepare the DevOps environment](/en/devops/preparacion/)
to clone the repository and configure S3.
