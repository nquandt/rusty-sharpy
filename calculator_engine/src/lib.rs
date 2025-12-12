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
// FFI EXPORTS
// ============================================================================

/// Adds two 32-bit integers.
/// 
/// # Safety
/// This function is safe to call with any two i32 values.
/// 
/// # Returns
/// Returns the sum of a and b, or an error code if overflow occurs.
#[no_mangle]
pub extern "C" fn calculator_add(a: i32, b: i32) -> i32 {
    match a.checked_add(b) {
        Some(result) => result,
        None => ERROR_OVERFLOW,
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

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn test_add_basic() {
        assert_eq!(calculator_add(5, 3), 8);
        assert_eq!(calculator_add(-5, 3), -2);
        assert_eq!(calculator_add(0, 0), 0);
    }

    #[test]
    fn test_add_overflow() {
        assert_eq!(calculator_add(i32::MAX, 1), ERROR_OVERFLOW);
        assert_eq!(calculator_add(i32::MIN, -1), ERROR_OVERFLOW);
    }

    #[test]
    fn test_add_f64() {
        assert_eq!(calculator_add_f64(5.5, 3.2), 8.7);
        assert_eq!(calculator_add_f64(-5.0, 3.0), -2.0);
    }
}

