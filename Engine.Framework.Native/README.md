# Engine.Framework.Native

This project contains the internal native method bindings for the Rusty Sharpy Graphics Engine.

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
internal static extern int window_create(WindowConfig config);
```

**New (LibraryImport):**
```csharp
[LibraryImport(DllName, EntryPoint = "window_create")]
[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
internal static partial WindowHandle window_create(WindowConfig config);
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
using System.Runtime.InteropServices;    // For LibraryImport, StructLayout, FieldOffset
using System.Runtime.InteropServices.Marshalling;  // For UnmanagedCallConv
```

### Struct Layout Guarantees

**Important**: `[StructLayout(LayoutKind.Sequential)]` does NOT guarantee C-compatible layout. It uses CLR alignment rules which may differ from C.

For guaranteed compatibility with Rust's `#[repr(C)]` structs, use `LayoutKind.Explicit` with `[FieldOffset]` attributes:

```csharp
[StructLayout(LayoutKind.Explicit)]
internal struct WindowConfig
{
    [FieldOffset(0)]
    internal unsafe byte* title;  // *const u8 = 8 bytes (64-bit)
    
    [FieldOffset(8)]  // Next field starts after 8 bytes
    internal nuint title_len;  // usize = 8 bytes
    
    [FieldOffset(16)]  // Next field starts after 16 bytes
    internal uint width;  // u32 = 4 bytes
}
```

This explicitly controls the memory layout to match Rust's `#[repr(C)]` struct exactly.

**Alternative**: For simple structs with same-sized fields, `LayoutKind.Sequential` often works, but `LayoutKind.Explicit` is safer and more explicit.

### Benefits

- **Better Performance**: Source-generated marshalling is more efficient
- **AOT Support**: Works with Native AOT compilation
- **Trimming Support**: Better compatibility with .NET trimming
- **Type Safety**: Improved compile-time checking
