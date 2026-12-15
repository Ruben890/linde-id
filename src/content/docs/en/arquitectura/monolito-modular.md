---
title: Modular monolith and source layout
description: See the backend module boundaries and what belongs in each layer.
sidebar:
  order: 3
---

The API deploys as a single ASP.NET Core host. Modules own their business rules and depend on shared
infrastructure through ports. This keeps local transactions and module boundaries explicit while reducing the
services an operator has to deploy.

| Module                   | Responsibility                                                  |
| ------------------------ | --------------------------------------------------------------- |
| Auth                     | Authentication, sessions, credentials, and authorization.       |
| Organization (`Company`) | Settings, applications, and environments.                       |
| Administration           | Operator-facing controls, roles, and issuing credentials.       |
| Verification             | Verification lifecycle, captures, attempts, and results.        |
| Documents                | OCR, MRZ, document profiles, and document validation.           |
| ConnectorGateway         | Delivery and persistence of authorized issuer work and results. |

## File layout

`Domain` contains invariants and value objects. `Application` contains use cases, DTOs, and ports.
`Infrastructure` contains repositories, adapters, messaging, and background hosting. `Presentation` contains HTTP
routes where the module owns them. The API host composes module dependencies and exposes shared endpoints.

Within `backend/src/Modules/Documents/`, start at `Documents.Domain` for rules,
`Documents.Application/Interfaces` and `Services` for the use cases, and `Documents.Infrastructure` for
`Hosting`, `Messaging`, `Mrz/Profiles`, `Ocr/Profiles`, `Persistence`, `Storage`, and `Transport`.
See the [full file trees for all modules](/arquitectura/monolito-modular/) for more detail.
