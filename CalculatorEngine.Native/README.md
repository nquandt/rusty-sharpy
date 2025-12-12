# CalculatorEngine.Native

This project contains the internal native method bindings for the Calculator Engine.

## LibraryImport Usage

This project uses `LibraryImport` instead of `DllImport` for better performance and AOT (Ahead-of-Time) compilation support.

### Key Differences from DllImport

1. **Class must be `partial`**: `internal static partial class NativeMethods`
2. **Methods must be `partial`**: `internal static partial int method(...)`
3. **No `extern` keyword**: Removed from method signatures
4. **Use `[UnmanagedCallConv]`**: For calling convention instead of `CallingConvention` parameter
5. **EntryPoint parameter**: Must be explicit in `LibraryImport` attribute

### Example Conversion

**Old (DllImport):**
```csharp
[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
internal static extern int calculator_add(int a, int b);
```

**New (LibraryImport):**
```csharp
[LibraryImport(DllName, EntryPoint = "calculator_add")]
[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
internal static partial int calculator_add(int a, int b);
```

### csbindgen Support

**Note**: csbindgen currently generates `DllImport` bindings. After generation, manually convert to `LibraryImport`:

1. Change class to `partial`
2. Remove `extern` keyword
3. Replace `[DllImport(...)]` with `[LibraryImport(...)]` and `[UnmanagedCallConv(...)]`
4. Add explicit `EntryPoint` parameter

### Required Using Directives

```csharp
using System.Runtime.CompilerServices;  // For CallConvCdecl
using System.Runtime.InteropServices;    // For LibraryImport
using System.Runtime.InteropServices.Marshalling;  // For UnmanagedCallConv
```

### Benefits

- **Better Performance**: Source-generated marshalling is more efficient
- **AOT Support**: Works with Native AOT compilation
- **Trimming Support**: Better compatibility with .NET trimming
- **Type Safety**: Improved compile-time checking

