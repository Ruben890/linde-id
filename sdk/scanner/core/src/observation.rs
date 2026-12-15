//! Localización y calidad visual sin clasificación de país ni decisión de autenticidad.
use crate::{geometry, image::Frame, quality};

/// Resultado de una observación. Las esquinas se conservan aunque la calidad sea baja.
pub struct DocumentObservation {
    /// Cuatro puntos en píxeles del fotograma original, o ausencia de contorno fiable.
    pub corners: Option<geometry::Quad>,
    /// Nitidez, iluminación y reflejos de la región detectada.
    pub quality: quality::Quality,
}

/// Busca el documento en un fotograma RGBA validado y mide su región.
/// No conserva fotogramas ni inventa esquinas cuando la geometría es insuficiente.
pub fn observe(frame: &Frame<'_>) -> DocumentObservation {
    let corners = geometry::detect(frame);
    let mut metrics = quality::measure(frame);
    if let Some(points) = corners
        && let Ok(mut cropped) = geometry::rectify(frame, &points, 320, 210)
    {
        if let Ok(region) = Frame::new(&cropped, 320, 210) {
            metrics = quality::measure(&region);
        }
        cropped.fill(0);
    }
    DocumentObservation {
        corners,
        quality: metrics,
    }
}
