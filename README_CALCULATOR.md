# Calculator Demo - Rust-C# FFI Example

This is a simple calculator application demonstrating the FFI patterns used in the Rusty Sharpy graphics engine project. It shows how to:

- Set up a Rust library with csbindgen for C# bindings
- Create FFI-safe functions following Rusty Sharpy patterns
- Build a C# console application that calls Rust functions
- Handle errors across the FFI boundary

## Project Structure

```
.
├── calculator_engine/          # Rust library
│   ├── src/
│   │   └── lib.rs              # FFI exports
│   ├── build.rs                # csbindgen integration
│   └── Cargo.toml
├── CalculatorApp/              # C# console application
│   ├── Program.cs              # Main entry point
│   ├── Calculator.cs           # Safe wrapper class
│   ├── NativeMethods.cs        # FFI bindings
│   └── CalculatorApp.csproj
└── CalculatorApp.sln           # Visual Studio solution
```

## Building

### Prerequisites

- Rust toolchain (install from https://rustup.rs/)
- .NET SDK 10.0 or later
- csbindgen (will be downloaded automatically via build.rs)

### Build Steps

1. **Build the Rust library:**
   ```bash
   cd calculator_engine
   cargo build --release
   ```

2. **Build the C# application:**
   ```bash
   cd ..
   dotnet build CalculatorApp.sln --configuration Release
   ```

   Note: The C# project expects the Rust DLL to be in `calculator_engine/target/release/`. 
   You may need to copy it manually or adjust the project file paths.

## Running

```bash
dotnet run --project CalculatorApp/CalculatorApp.csproj
```

Or run the executable directly:
```bash
CalculatorApp/bin/Release/net10.0/CalculatorApp.exe
```

## Patterns Demonstrated

### 1. FFI-Safe Types
- Using `i32` and `f64` (blittable types)
- No Rust-specific types (`String`, `Vec`, `Option`) across FFI

### 2. Error Handling
- Rust returns error codes (`ERROR_SUCCESS`, `ERROR_OVERFLOW`)
- C# converts error codes to exceptions
- Never panics across FFI boundary

### 3. Safe Abstractions
- `Calculator` class hides unsafe `NativeMethods` calls
- Developers use safe C# API, not raw FFI

### 4. Documentation
- Rust functions have `///` documentation
- C# classes have XML documentation (`///`)
- Clear error messages

## Testing

Run Rust tests:
```bash
cd calculator_engine
cargo test
```

Run C# application tests (if you add them):
```bash
dotnet test CalculatorApp.sln
```

## Next Steps

This simple example demonstrates the core FFI patterns. For the full graphics engine:

1. Add more complex types (structs with `#[repr(C)]`)
2. Implement command buffer pattern for batching
3. Add resource management (handles, cleanup)
4. Add platform-specific code paths
5. Implement full error handling system

## Troubleshooting

### DLL Not Found
- Ensure the Rust library is built in release mode
- Check that the DLL is in the output directory
- On Linux/Mac, ensure library path is set correctly

### Build Errors
- Ensure csbindgen is available (cargo will download it)
- Check Rust and .NET SDK versions
- Verify all paths in project files are correct

