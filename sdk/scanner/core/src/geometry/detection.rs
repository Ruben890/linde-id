use super::{Point, Quad, valid};
use crate::image::Frame;
use image::{GrayImage, Luma};
use imageproc::{
    contours::find_contours,
    contrast::{ThresholdType, otsu_level, threshold},
    distance_transform::Norm,
    edges::canny,
    geometry::{approximate_polygon_dp, arc_length},
    morphology::close,
};

// Independent closed contours only; never combine unrelated background edges.
// Geometric guidance does not classify documents or attest authenticity.
/// Busca una tarjeta completa y devuelve esquinas medidas, o None si no hay contorno fiable.
pub fn detect(frame: &Frame<'_>) -> Option<Quad> {
    let scale = (640.0 / frame.width.max(frame.height) as f64).min(1.0);
    let width = (frame.width as f64 * scale) as u32;
    let height = (frame.height as f64 * scale) as u32;
    let gray = GrayImage::from_fn(width, height, |x, y| {
        Luma([frame.luma(
            (f64::from(x) / scale) as usize,
            (f64::from(y) / scale) as usize,
        ) as u8])
    });
    if let Some(quad) = locate(&gray, frame, scale) {
        return Some(quad);
    }
    if scale == 1.0 {
        return None;
    }
    // A bounded second representation avoids aliasing on rotated outlines. Keep the
    // fast point-sampled path for normal captures; never alter the upload pixels.
    let mut source = GrayImage::from_fn(frame.width as u32, frame.height as u32, |x, y| {
        Luma([frame.luma(x as usize, y as usize) as u8])
    });
    let filtered = image::imageops::resize(
        &source,
        width,
        height,
        image::imageops::FilterType::Triangle,
    );
    source.as_mut().fill(0);
    locate(&filtered, frame, scale)
}

fn locate(gray: &GrayImage, frame: &Frame<'_>, scale: f64) -> Option<Quad> {
    let level = otsu_level(gray);
    let mut best = None;
    let mut best_area = 0.0;
    for mode in [ThresholdType::Binary, ThresholdType::BinaryInverted] {
        let binary = threshold(gray, level, mode);
        candidates(&binary, frame, scale, &mut best, &mut best_area);
    }
    // Edges also recover outlines under uneven lighting with the same geometry gates.
    let edges = close(&canny(gray, 30.0, 80.0), Norm::LInf, 1);
    candidates(&edges, frame, scale, &mut best, &mut best_area);
    best
}

fn candidates(
    binary: &GrayImage,
    frame: &Frame<'_>,
    scale: f64,
    best: &mut Option<Quad>,
    best_area: &mut f64,
) {
    for mut contour in find_contours::<i32>(binary) {
        if contour.points.len() < 40 {
            continue;
        }
        // imageproc keeps the first curve point during simplification. Start at an
        // observed corner, not the top of a curved page, to avoid a spurious fifth vertex.
        let start = contour
            .points
            .iter()
            .enumerate()
            .min_by_key(|(_, point)| point.x + point.y)
            .map_or(0, |(index, _)| index);
        contour.points.rotate_left(start);
        let perimeter = arc_length(&contour.points, true);
        let mut polygon = approximate_polygon_dp(&contour.points, perimeter * 0.015, true);
        // A slightly bowed page can retain an extra point at the stricter tolerance.
        // One bounded fallback uses the same measured contour and geometry checks.
        if polygon.len() > 4 {
            polygon = approximate_polygon_dp(&contour.points, perimeter * 0.02, true);
        }
        if polygon.len() != 4 {
            continue;
        }
        let mut quad: Quad = std::array::from_fn(|i| Point {
            x: f64::from(polygon[i].x) / scale,
            y: f64::from(polygon[i].y) / scale,
        });
        let start = (0..4)
            .min_by(|&a, &b| (quad[a].x + quad[a].y).total_cmp(&(quad[b].x + quad[b].y)))
            .unwrap_or(0);
        quad.rotate_left(start);
        if quad[1].x < quad[3].x {
            quad.swap(1, 3);
        }
        if !valid(&quad, frame.width, frame.height) {
            continue;
        }
        let lengths: [f64; 4] = std::array::from_fn(|i| {
            (quad[i].x - quad[(i + 1) % 4].x).hypot(quad[i].y - quad[(i + 1) % 4].y)
        });
        let ratio = (lengths[0] + lengths[2]) / (lengths[1] + lengths[3]);
        if !(1.15..=1.95).contains(&ratio)
            || lengths[0].min(lengths[2]) / lengths[0].max(lengths[2]) < 0.65
            || lengths[1].min(lengths[3]) / lengths[1].max(lengths[3]) < 0.65
        {
            continue;
        }
        let area = (0..4)
            .map(|i| quad[i].x * quad[(i + 1) % 4].y - quad[(i + 1) % 4].x * quad[i].y)
            .sum::<f64>()
            / 2.0;
        if area > (frame.width * frame.height) as f64 * 0.9 {
            continue;
        }
        if area > *best_area {
            *best_area = area;
            *best = Some(quad);
        }
    }
}
