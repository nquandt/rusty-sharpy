using CalculatorEngine.Native;

namespace CalculatorEngine;

/// <summary>
/// Provides a safe wrapper around the native calculator engine.
/// Follows the Rusty Sharpy pattern of hiding unsafe code behind safe abstractions.
/// 
/// This is the public API - developers should only use this class, never NativeMethods directly.
/// </summary>
public static class Calculator
{
    /// <summary>
    /// Adds two integers.
    /// </summary>
    /// <param name="a">First number</param>
    /// <param name="b">Second number</param>
    /// <returns>The sum of a and b</returns>
    /// <exception cref="CalculatorException">Thrown if overflow occurs</exception>
    public static int Add(int a, int b)
    {
        var result = NativeMethods.calculator_add(a, b);
        
        // Check for error codes
        if (result == NativeMethods.ERROR_OVERFLOW)
        {
            throw new CalculatorException("Integer overflow occurred during addition");
        }
        
        return result;
    }
    
    /// <summary>
    /// Adds two floating-point numbers.
    /// </summary>
    /// <param name="a">First number</param>
    /// <param name="b">Second number</param>
    /// <returns>The sum of a and b</returns>
    public static double Add(double a, double b)
    {
        return NativeMethods.calculator_add_f64(a, b);
    }
}

/// <summary>
/// Exception thrown when calculator operations fail.
/// </summary>
public class CalculatorException : Exception
{
    public CalculatorException(string message) : base(message)
    {
    }
}

