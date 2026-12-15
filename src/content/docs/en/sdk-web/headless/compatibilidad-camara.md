---
title: Browser camera compatibility
description: Understand lens selection, autofocus, framing, and recovery from permission errors.
---

On supported mobile browsers the adapter requests video and prefers the rear lens. It requests continuous
autofocus when advertised, and it can keep capture available if the focus operation fails. The browser selects
the available camera. Frame tracking adapts the view and crop; it does not operate hardware zoom.

| Situation                         | Integration behavior                                        |
| --------------------------------- | ----------------------------------------------------------- |
| Permission denied                 | Explain how to enable site camera access and provide retry. |
| Camera frame callback unavailable | The Scanner uses its timed fallback.                        |
| Desktop capture                   | Offer mobile handoff when pairing is configured.            |
| Passport                          | Choose a valid image of the data page.                      |
| Facial capture                    | Follow the requirements of the configured facial provider.  |

Serve the flow securely, subscribe before starting a custom camera, and keep the same video element through
capture and review. Verify permissions, lens selection, lighting, and recovery on physical devices.
