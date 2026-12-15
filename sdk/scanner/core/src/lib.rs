//! Core visual portable: recibe píxeles RGBA y devuelve geometría/calidad, sin red ni PII persistente.
/// Geometría y rectificación de contornos.
pub mod geometry;
/// Fotogramas RGBA con límites de memoria.
pub mod image;
pub mod observation;
/// Medidas locales de detalle, luz y reflejos.
pub mod quality;

#[cfg(target_arch = "wasm32")]
mod bindings;
