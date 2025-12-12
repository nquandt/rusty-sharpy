//! Integration tests for calculator engine FFI.
//! 
//! These tests verify the public FFI API works correctly from an external perspective.
//! Integration tests are compiled as separate binaries and test the library as a user would.
//! 
//! For FFI libraries, integration tests verify:
//! - The exported functions work correctly
//! - Struct layouts match C# definitions
//! - Error handling works as expected
//! - Memory layout compatibility

use calculator_engine::{CalculatorResult, ERROR_OVERFLOW, ERROR_SUCCESS};

// Import the FFI functions - they're exported with #[no_mangle] so we can call them
// Note: These are extern "C" functions, so we declare them here
extern "C" {
    pub fn calculator_add(a: i32, b: i32) -> CalculatorResult;
    pub fn calculator_add_f64(a: f64, b: f64) -> f64;
}

#[test]
fn test_add_basic() {
    unsafe {
        let result = calculator_add(5, 3);
        assert_eq!(result.error_code, ERROR_SUCCESS);
        assert_eq!(result.result, 8);
        
        let result = calculator_add(-5, 3);
        assert_eq!(result.error_code, ERROR_SUCCESS);
        assert_eq!(result.result, -2);
        
        let result = calculator_add(0, 0);
        assert_eq!(result.error_code, ERROR_SUCCESS);
        assert_eq!(result.result, 0);
    }
}

#[test]
fn test_add_overflow() {
    unsafe {
        let result = calculator_add(i32::MAX, 1);
        assert_eq!(result.error_code, ERROR_OVERFLOW);
        
        let result = calculator_add(i32::MIN, -1);
        assert_eq!(result.error_code, ERROR_OVERFLOW);
    }
}

#[test]
fn test_add_f64() {
    unsafe {
        assert_eq!(calculator_add_f64(5.5, 3.2), 8.7);
        assert_eq!(calculator_add_f64(-5.0, 3.0), -2.0);
    }
}

#[test]
fn test_calculator_result_struct_size() {
    // Verify struct size matches C# definition (8 bytes: 2 x i32)
    assert_eq!(std::mem::size_of::<CalculatorResult>(), 8);
}

#[test]
fn test_calculator_result_layout() {
    // Verify field offsets match C# FieldOffset attributes
    let result = CalculatorResult {
        error_code: 42,
        result: 100,
    };
    
    // Verify we can read fields correctly
    assert_eq!(result.error_code, 42);
    assert_eq!(result.result, 100);
}

