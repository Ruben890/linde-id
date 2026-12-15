---
title: OCR profiles
description: Understand document profiles, MRZ parsing, and country-specific rules.
sidebar:
  order: 2
---

Documents uses shared OCR and MRZ services. A document profile supplies the country- and document-specific
layout, extraction, and validation decisions. Configure profiles through dependency injection.

Keep issuer formatting and rereads inside the profile. Keep generic parsing, ambiguity handling, checksum
verification, cross-side consistency, and business decisions in the respective documented stages. A new
profile requires supporting evidence and tests for the editions it claims to support.

See [validation workers](/en/arquitectura/flujo-validacion/) and the
[detailed profile guide](/arquitectura/perfiles-ocr/).
