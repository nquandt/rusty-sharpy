//! Calculator Engine - Rust FFI Library
//! 
//! This library provides a simple calculator interface via FFI
//! following the Rusty Sharpy patterns.

// ============================================================================
// ERROR CODES
// ============================================================================

/// Success - operation completed successfully
pub const ERROR_SUCCESS: i32 = 0;

/// Invalid parameter provided
pub const ERROR_INVALID_PARAMETER: i32 = -1;

/// Operation overflowed
pub const ERROR_OVERFLOW: i32 = -2;

// ============================================================================
// FFI TYPES
// ============================================================================

/// Result of a calculator operation.
/// Contains both the error code and the result value.
#[repr(C)]
#[derive(Copy, Clone, Debug, PartialEq)]
pub struct CalculatorResult {
    /// Error code: ERROR_SUCCESS (0) on success, negative on error
    pub error_code: i32,
    /// The result value (only valid if error_code == ERROR_SUCCESS)
    pub result: i32,
}

// ============================================================================
// FFI EXPORTS
// ============================================================================

/// Adds two 32-bit integers.
/// 
/// # Safety
/// This function is safe to call with any two i32 values.
/// 
/// # Returns
/// Returns a CalculatorResult containing the error code and result.
#[no_mangle]
pub extern "C" fn calculator_add(a: i32, b: i32) -> CalculatorResult {
    match a.checked_add(b) {
        Some(sum) => CalculatorResult {
            error_code: ERROR_SUCCESS,
            result: sum,
        },
        None => CalculatorResult {
            error_code: ERROR_OVERFLOW,
            result: 0, // Result is undefined on error
        },
    }
}

/// Adds two 64-bit floating point numbers.
/// 
/// # Safety
/// This function is safe to call with any two f64 values.
/// 
/// # Returns
/// Returns the sum of a and b. Always succeeds (no overflow for f64).
#[no_mangle]
pub extern "C" fn calculator_add_f64(a: f64, b: f64) -> f64 {
    a + b
}
