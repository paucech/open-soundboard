//! DeepFilterNet 3 per Open Soundboard, con il modello già dentro.
//! L'interfaccia C del progetto originale chiude il programma a ogni errore: qui l'errore torna a chi chiama.

use df::tract::{DfParams, DfTract, RuntimeParams};
use ndarray::{ArrayView2, ArrayViewMut2};
use std::panic::{catch_unwind, AssertUnwindSafe};
use std::ptr::null_mut;
use std::slice::{from_raw_parts, from_raw_parts_mut};

/// 10 ms a 48 kHz.
const FRAME: usize = 480;

/// Nullo se il motore non parte. `limit_db`: di quanto può abbassare i rumori al massimo.
#[no_mangle]
pub extern "C" fn voicecleaner_create(limit_db: f32) -> *mut DfTract {
    catch_unwind(|| {
        // Le stesse soglie del programma ufficiale: con quelle predefinite della libreria la voce si rovina.
        let settings = RuntimeParams::default_with_ch(1).with_atten_lim(limit_db).with_thresholds(-15.0, 35.0, 35.0);
        let engine = DfTract::new(DfParams::default(), &settings).ok()?;
        (engine.hop_size == FRAME).then(|| Box::into_raw(Box::new(engine)))
    })
    .ok()
    .flatten()
    .unwrap_or(null_mut())
}

/// Ripulisce 480 campioni; escono 30 ms dopo. Falso se il risultato non si può usare.
///
/// # Safety
/// `engine` viene da `voicecleaner_create`, `input` e `output` hanno 480 campioni.
#[no_mangle]
pub unsafe extern "C" fn voicecleaner_process(engine: *mut DfTract, input: *const f32, output: *mut f32) -> bool {
    let (engine, input, output) = (&mut *engine, from_raw_parts(input, FRAME), from_raw_parts_mut(output, FRAME));
    catch_unwind(AssertUnwindSafe(|| {
        let input = ArrayView2::from_shape((1, FRAME), input).unwrap();
        let clean = ArrayViewMut2::from_shape((1, FRAME), &mut *output).unwrap();
        engine.process(input, clean).is_ok()
    }))
    .unwrap_or(false)
        && output.iter().all(|sample| sample.is_finite())
}

/// # Safety
/// `engine` viene da `voicecleaner_create` e non si usa più.
#[no_mangle]
pub unsafe extern "C" fn voicecleaner_destroy(engine: *mut DfTract) {
    let engine = Box::from_raw(engine);
    let _ = catch_unwind(AssertUnwindSafe(|| drop(engine)));
}
