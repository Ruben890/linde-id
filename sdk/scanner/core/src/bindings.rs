use crate::{geometry, image::Frame, observation::observe, quality};
use wasm_bindgen::prelude::*;

/// Versión SemVer del core cargado; devuelve un String sin acceder a la red.
#[wasm_bindgen]
pub fn version() -> String {
    env!("CARGO_PKG_VERSION").to_owned()
}

/// Recibe bytes RGBA y ancho/alto en píxeles; devuelve [nitidez, iluminación, reflejos].
#[wasm_bindgen]
pub fn measure_document(rgba: &[u8], width: usize, height: usize) -> Result<Vec<f64>, JsError> {
    let frame = Frame::new(rgba, width, height).map_err(JsError::new)?;
    let metrics = quality::measure_document(&frame);
    Ok(vec![metrics.sharpness, metrics.illumination, metrics.glare])
}

/// Recibe RGBA, ancho y alto. Devuelve [versión, nitidez, iluminación, reflejos, x0,y0,…,x3,y3].
/// Sin contorno fiable devuelve solo las cuatro métricas; no acredita autenticidad.
#[wasm_bindgen]
pub fn analyze(rgba: &[u8], width: usize, height: usize) -> Result<Vec<f64>, JsError> {
    let frame = Frame::new(rgba, width, height).map_err(JsError::new)?;
    let observation = observe(&frame);
    let metrics = observation.quality;
    let mut result = vec![1.0, metrics.sharpness, metrics.illumination, metrics.glare];
    if let Some(quad) = observation.corners {
        for point in quad {
            result.extend([point.x, point.y]);
        }
    }
    Ok(result)
}

/// Recibe RGBA, dimensiones y ocho coordenadas del contorno; devuelve RGBA rectificado.
/// output_width y output_height son dimensiones en píxeles. Rechaza geometría inválida.
#[wasm_bindgen]
pub fn rectify(
    rgba: &[u8],
    width: usize,
    height: usize,
    corners: &[f64],
    output_width: usize,
    output_height: usize,
) -> Result<Vec<u8>, JsError> {
    if corners.len() != 8 {
        return Err(JsError::new("INVALID_QUAD"));
    }
    let frame = Frame::new(rgba, width, height).map_err(JsError::new)?;
    let quad = std::array::from_fn(|i| geometry::Point {
        x: corners[i * 2],
        y: corners[i * 2 + 1],
    });
    geometry::rectify(&frame, &quad, output_width, output_height).map_err(JsError::new)
}
