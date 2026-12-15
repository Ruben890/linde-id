use crate::image::Frame;

mod document;
pub use document::measure_document;

/// Medidas visuales independientes del país y de las reglas de identidad.
pub struct Quality {
    /// Varianza de Laplaciano; valores mayores indican detalle.
    pub sharpness: f64,
    /// Luminancia media `[0,255]`.
    pub illumination: f64,
    /// Proporción de píxeles saturados `[0,1]`.
    pub glare: f64,
}

/// Calcula calidad visual de un fotograma sin conservar píxeles.
pub fn measure(frame: &Frame<'_>) -> Quality {
    let mut sum = 0.0;
    let mut laplacian = 0.0;
    let mut square = 0.0;
    let mut saturated = 0usize;
    let mut count = 0usize;
    for y in 1..frame.height - 1 {
        for x in 1..frame.width - 1 {
            let value = frame.luma(x, y);
            let delta = frame.luma(x - 1, y)
                + frame.luma(x + 1, y)
                + frame.luma(x, y - 1)
                + frame.luma(x, y + 1)
                - 4.0 * value;
            sum += value;
            laplacian += delta;
            square += delta * delta;
            saturated += usize::from(value >= 250.0);
            count += 1;
        }
    }
    let n = count as f64;
    Quality {
        sharpness: (square / n - (laplacian / n).powi(2)).max(0.0),
        illumination: sum / n,
        glare: saturated as f64 / n,
    }
}
