use super::{Quality, measure};
use crate::image::Frame;
use image::{GenericImageView, ImageBuffer, Rgba, imageops};

const DETAIL_DIMENSION: u32 = 1200;
const PRINT_DIMENSION: u32 = 512;

/// Mide detalle interior del documento rectificado, excluyendo bordes y fondo.
pub fn measure_document(frame: &Frame<'_>) -> Quality {
    let pixels =
        ImageBuffer::<Rgba<u8>, _>::from_raw(frame.width as u32, frame.height as u32, frame.rgba)
            .expect("Frame dimensions were validated");
    let inset_x = frame.width as u32 / 25;
    let inset_y = frame.height as u32 / 25;
    let region = imageops::crop_imm(
        &pixels,
        inset_x,
        inset_y,
        frame.width as u32 - 2 * inset_x,
        frame.height as u32 - 2 * inset_y,
    );
    let longest_edge = region.width().max(region.height());
    let sample = |maximum: u32| {
        let scale = (f64::from(maximum) / f64::from(longest_edge)).min(1.0);
        let width = (f64::from(region.width()) * scale) as u32;
        let height = (f64::from(region.height()) * scale) as u32;
        let mut normalized =
            imageops::resize(&*region, width, height, imageops::FilterType::Triangle);
        let metrics = measure(&Frame {
            rgba: normalized.as_raw(),
            width: width as usize,
            height: height as usize,
        });
        normalized.as_mut().fill(0);
        metrics
    };
    let mut metrics = sample(DETAIL_DIMENSION);
    if longest_edge > PRINT_DIMENSION {
        // The Laplacian of readable print falls when the same glyph spans more pixels.
        // Recover that signal at a second scale without changing illumination or glare.
        metrics.sharpness = metrics.sharpness.max(sample(PRINT_DIMENSION).sharpness);
    }
    metrics
}
