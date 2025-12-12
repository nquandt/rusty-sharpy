using CalculatorEngine;

namespace CalculatorApp;

/// <summary>
/// Simple calculator console application demonstrating FFI patterns.
/// </summary>
class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine("=== Calculator Demo ===");
        Console.WriteLine("This demonstrates Rust-C# FFI following Rusty Sharpy patterns");
        Console.WriteLine();
        
        // Test integer addition
        TestIntegerAddition();
        
        // Test floating-point addition
        TestFloatingPointAddition();
        
        // Interactive mode
        RunInteractiveMode();
    }
    
    static void TestIntegerAddition()
    {
        Console.WriteLine("--- Integer Addition Tests ---");
        
        try
        {
            var result1 = Calculator.Add(5, 3);
            Console.WriteLine($"5 + 3 = {result1}");
            
            var result2 = Calculator.Add(-10, 15);
            Console.WriteLine($"-10 + 15 = {result2}");
            
            var result3 = Calculator.Add(0, 0);
            Console.WriteLine($"0 + 0 = {result3}");
            
            // Test that -2 as a legitimate result works (not confused with error code)
            var result4 = Calculator.Add(-5, 3);
            Console.WriteLine($"-5 + 3 = {result4} (legitimate -2, not error code)");
            
            // Test overflow
            try
            {
                var overflow = Calculator.Add(int.MaxValue, 1);
                Console.WriteLine($"Overflow test: {overflow}");
            }
            catch (CalculatorException ex)
            {
                Console.WriteLine($"Overflow handled correctly: {ex.Message}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
        }
        
        Console.WriteLine();
    }
    
    static void TestFloatingPointAddition()
    {
        Console.WriteLine("--- Floating-Point Addition Tests ---");
        
        try
        {
            var result1 = Calculator.Add(5.5, 3.2);
            Console.WriteLine($"5.5 + 3.2 = {result1}");
            
            var result2 = Calculator.Add(-10.7, 15.3);
            Console.WriteLine($"-10.7 + 15.3 = {result2}");
            
            var result3 = Calculator.Add(0.0, 0.0);
            Console.WriteLine($"0.0 + 0.0 = {result3}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
        }
        
        Console.WriteLine();
    }
    
    static void RunInteractiveMode()
    {
        Console.WriteLine("--- Interactive Mode ---");
        Console.WriteLine("Enter two numbers to add (or 'q' to quit):");
        Console.WriteLine();
        
        while (true)
        {
            Console.Write("First number: ");
            var input1 = Console.ReadLine();
            
            if (string.IsNullOrWhiteSpace(input1) || input1.ToLower() == "q")
            {
                break;
            }
            
            Console.Write("Second number: ");
            var input2 = Console.ReadLine();
            
            if (string.IsNullOrWhiteSpace(input2) || input2.ToLower() == "q")
            {
                break;
            }
            
            try
            {
                if (int.TryParse(input1, out var a) && int.TryParse(input2, out var b))
                {
                    var result = Calculator.Add(a, b);
                    Console.WriteLine($"Result: {a} + {b} = {result}");
                }
                else if (double.TryParse(input1, out var da) && double.TryParse(input2, out var db))
                {
                    var result = Calculator.Add(da, db);
                    Console.WriteLine($"Result: {da} + {db} = {result}");
                }
                else
                {
                    Console.WriteLine("Invalid input. Please enter valid numbers.");
                }
            }
            catch (CalculatorException ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }
            
            Console.WriteLine();
        }
        
        Console.WriteLine("Goodbye!");
    }
}

