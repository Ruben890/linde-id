/// Límite de píxeles aceptados: 2560 × 1920.
pub const MAX_PIXELS: usize = 2560 * 1920;

/// Vista prestada RGBA; construir con new para validar dimensiones y longitud.
pub struct Frame<'a> {
    /// Buffer de cuatro canales por píxel.
    pub rgba: &'a [u8],
    /// Ancho en píxeles.
    pub width: usize,
    /// Alto en píxeles.
    pub height: usize,
}

impl<'a> Frame<'a> {
    /// Valida dimensiones, longitud RGBA y límites sin copiar el buffer.
    pub fn new(rgba: &'a [u8], width: usize, height: usize) -> Result<Self, &'static str> {
        let pixels = width.checked_mul(height).ok_or("FRAME_TOO_LARGE")?;
        if width < 16 || height < 16 || pixels > MAX_PIXELS || pixels * 4 != rgba.len() {
            return Err("INVALID_FRAME");
        }
        Ok(Self {
            rgba,
            width,
            height,
        })
    }

    /// Luminancia `[0,255]` de una coordenada situada dentro del fotograma.
    pub fn luma(&self, x: usize, y: usize) -> f64 {
        let i = (y * self.width + x) * 4;
        0.2126 * f64::from(self.rgba[i])
            + 0.7152 * f64::from(self.rgba[i + 1])
            + 0.0722 * f64::from(self.rgba[i + 2])
    }
}
