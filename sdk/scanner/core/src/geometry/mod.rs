mod detection;
mod perspective;
pub use detection::detect;
pub use perspective::rectify;

/// Coordenada en píxeles del fotograma de entrada.
#[derive(Clone, Copy, Debug)]
pub struct Point {
    /// Coordenada horizontal.
    pub x: f64,
    /// Coordenada vertical.
    pub y: f64,
}

/// Cuatro esquinas desde la superior izquierda, en sentido horario.
pub type Quad = [Point; 4];

/// Comprueba convexidad, límites y área mínima; recibe dimensiones en píxeles.
pub fn valid(quad: &Quad, width: usize, height: usize) -> bool {
    let mut area = 0.0;
    for i in 0..4 {
        let a = quad[i];
        let b = quad[(i + 1) % 4];
        let c = quad[(i + 2) % 4];
        if !a.x.is_finite()
            || !a.y.is_finite()
            || a.x < 1.0
            || a.y < 1.0
            || a.x >= (width - 1) as f64
            || a.y >= (height - 1) as f64
            || (b.x - a.x) * (c.y - b.y) - (b.y - a.y) * (c.x - b.x) <= 0.0
        {
            return false;
        }
        area += a.x * b.y - b.x * a.y;
    }
    area / 2.0 > (width * height) as f64 * 0.15
}
