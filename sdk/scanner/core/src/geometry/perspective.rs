use super::{Quad, valid};
use crate::image::{Frame, MAX_PIXELS};
use image::{Rgba, RgbaImage};
use imageproc::geometric_transformations::{Interpolation, Projection, warp_into};

/// Recibe fotograma, esquinas y dimensiones de salida; devuelve RGBA rectificado o error.
pub fn rectify(
    frame: &Frame<'_>,
    quad: &Quad,
    width: usize,
    height: usize,
) -> Result<Vec<u8>, &'static str> {
    let pixels = width.checked_mul(height).ok_or("FRAME_TOO_LARGE")?;
    if width < 16 || height < 16 || pixels > MAX_PIXELS || !valid(quad, frame.width, frame.height) {
        return Err("INVALID_QUAD");
    }
    let source = RgbaImage::from_raw(frame.width as u32, frame.height as u32, frame.rgba.to_vec())
        .ok_or("INVALID_FRAME")?;
    let from = quad.map(|p| (p.x as f32, p.y as f32));
    let to = [
        (0.0, 0.0),
        ((width - 1) as f32, 0.0),
        ((width - 1) as f32, (height - 1) as f32),
        (0.0, (height - 1) as f32),
    ];
    let projection = Projection::from_control_points(from, to).ok_or("INVALID_QUAD")?;
    let mut output = RgbaImage::new(width as u32, height as u32);
    warp_into(
        &source,
        &projection,
        Interpolation::Bilinear,
        Rgba([0, 0, 0, 255]),
        &mut output,
    );
    Ok(output.into_raw())
}
