# 7. FFI Boundary Design

## 7.1 FFI Design Principles

1. **Type Safety**: Use `#[repr(C)]` in Rust, `[StructLayout(Explicit)]` with `[FieldOffset]` in C# for guaranteed layout compatibility
2. **Blittable Types**: Prefer primitives (f32, i32, u32) over complex types
3. **Error Handling**: Return error codes, never throw exceptions across FFI
4. **Memory Ownership**: Caller allocates, callee uses, caller frees
5. **String Handling**: Pass as `*const u8` + length, UTF-8 encoded
6. **Callbacks**: Use function pointers with `extern "C"` ABI
7. **Memory Layout**: **CRITICAL** - Struct layouts MUST match exactly between Rust and C#. Use explicit field offsets to guarantee compatibility.

## 7.2 Type Mapping

| Rust Type | C# Type | Notes |
|-----------|---------|-------|
| `i8` | `sbyte` | Blittable |
| `u8` | `byte` | Blittable |
| `i16` | `short` | Blittable |
| `u16` | `ushort` | Blittable |
| `i32` | `int` | Blittable |
| `u32` | `uint` | Blittable |
| `i64` | `long` | Blittable |
| `u64` | `ulong` | Blittable |
| `f32` | `float` | Blittable |
| `f64` | `double` | Blittable |
| `bool` | `byte` | Use 0/1, not C# bool |
| `*const T` | `T*` (unsafe) | Raw pointer |
| `*mut T` | `T*` (unsafe) | Raw pointer |
| `Option<T>` | ❌ | Not FFI-safe |
| `String` | ❌ | Use `*const u8` + len |
| `Vec<T>` | ❌ | Use pointer + len |
| `#[repr(C)] struct` | `[StructLayout(Explicit)]` with `[FieldOffset]` | FFI-safe (guaranteed) |
| `#[repr(C)] struct` | `[StructLayout(Sequential)]` | FFI-safe (usually, but not guaranteed) |

## 7.2.1 Memory Layout: Critical Importance

**⚠️ CRITICAL**: Memory layout mismatches between Rust and C# cause silent data corruption, crashes, and security vulnerabilities. This is one of the most common and dangerous FFI bugs.

### Why Memory Layout Matters

When Rust and C# pass structs across FFI boundaries, they must agree on:
1. **Field order**: Fields must be in the same order
2. **Field offsets**: Each field must start at the same byte offset
3. **Field sizes**: Each field must be the same size
4. **Padding/alignment**: Padding bytes must match exactly
5. **Total size**: The entire struct must be the same size

### The Problem with Sequential Layout

`[StructLayout(LayoutKind.Sequential)]` does **NOT** guarantee C-compatible layout:

- Uses CLR alignment rules, which may differ from C alignment rules
- Padding behavior can vary between platforms (x86 vs x64)
- Field alignment may differ from C's natural alignment
- Works "usually" but fails silently when it doesn't

**Example of failure:**
```csharp
// C# - Sequential layout (may add padding)
[StructLayout(LayoutKind.Sequential)]
struct BadStruct {
    byte flag;      // Offset 0, size 1
    int value;      // Offset 4 (CLR may pad to 4-byte boundary), size 4
    // Total size: 8 bytes
}

// Rust - C layout (no padding between fields)
#[repr(C)]
struct BadStruct {
    flag: u8,      // Offset 0, size 1
    value: i32,    // Offset 1 (no padding), size 4
    // Total size: 5 bytes (but may be padded to 8 for alignment)
}
```

**Result**: Fields misalign, causing:
- Reading wrong values
- Writing to wrong memory locations
- Buffer overflows
- Undefined behavior

### The Solution: Explicit Layout

Always use `LayoutKind.Explicit` with `[FieldOffset]` for guaranteed compatibility:

```rust
// Rust
#[repr(C)]
pub struct CalculatorResult {
    pub error_code: i32,  // Offset 0, size 4
    pub result: i32,      // Offset 4, size 4
}
```

```csharp
// C# - Explicit layout guarantees match
[StructLayout(LayoutKind.Explicit)]
internal struct CalculatorResult
{
    [FieldOffset(0)]
    internal int error_code;  // Offset 0, size 4
    
    [FieldOffset(4)]  // Explicitly after 4 bytes
    internal int result;      // Offset 4, size 4
}
```

### Best Practices

1. **Always use `LayoutKind.Explicit`** for FFI structs
2. **Document field offsets** in comments
3. **Verify struct sizes** match (use `Marshal.SizeOf<T>()` in C#, `std::mem::size_of::<T>()` in Rust)
4. **Test on multiple platforms** (x86, x64, ARM)
5. **Use unit tests** to verify layout compatibility
6. **Never assume** `Sequential` will work - it's not guaranteed

### Verifying Layout Compatibility

```csharp
// C# - Verify struct size matches Rust
var size = Marshal.SizeOf<CalculatorResult>();
Debug.Assert(size == 8, "Struct size must match Rust definition");
```

```rust
// Rust - Verify struct size
#[test]
fn test_struct_size() {
    assert_eq!(std::mem::size_of::<CalculatorResult>(), 8);
}
```

### Common Pitfalls

1. **❌ Using `LayoutKind.Sequential`** - Not guaranteed to match C layout
2. **❌ Assuming field order** - Always verify with explicit offsets
3. **❌ Ignoring padding** - Explicit offsets prevent padding issues
4. **❌ Not testing on all platforms** - Layout can differ by platform
5. **❌ Mixing struct and class** - Use `struct` for value types, never `class`

### Platform-Specific Considerations

- **x86 (32-bit)**: 4-byte alignment common
- **x64 (64-bit)**: 8-byte alignment for pointers, 4-byte for ints
- **ARM**: May have different alignment requirements
- **WebAssembly**: Follows target platform rules

**Always use explicit offsets** to avoid platform-specific issues.

## 7.3 String Passing Pattern

```rust
// Rust side - receiving a string
#[no_mangle]
pub extern "C" fn example_function(
    text: *const u8,
    text_len: usize,
) -> i32 {
    if text.is_null() {
        return -1;
    }
    
    unsafe {
        let slice = std::slice::from_raw_parts(text, text_len);
        let text = std::str::from_utf8(slice).ok()?;
        
        // Use text...
    }
    
    0
}
```

```csharp
// C# side - passing a string
public static void ExampleFunction(string text)
{
    var bytes = Encoding.UTF8.GetBytes(text);
    unsafe
    {
        fixed (byte* ptr = bytes)
        {
            NativeMethods.example_function(ptr, (nuint)bytes.Length);
        }
    }
}
```

## 7.4 Error Handling Pattern

```rust
// Rust returns error codes
pub const ERROR_SUCCESS: i32 = 0;
pub const ERROR_INVALID_HANDLE: i32 = -1;
pub const ERROR_OUT_OF_MEMORY: i32 = -2;
pub const ERROR_INVALID_PARAMETER: i32 = -3;

#[no_mangle]
pub extern "C" fn risky_operation() -> i32 {
    match try_operation() {
        Ok(_) => ERROR_SUCCESS,
        Err(e) => {
            log_error(&e);
            ERROR_INVALID_PARAMETER
        }
    }
}
```

```csharp
// C# checks return codes and throws managed exceptions
public static void RiskyOperation()
{
    var result = NativeMethods.risky_operation();
    
    if (result != 0)
    {
        throw new EngineException(GetErrorMessage(result));
    }
}
```

## 7.5 Callback Pattern

```rust
// Rust defines callback type
pub type EventCallback = extern "C" fn(InputEvent);

#[no_mangle]
pub extern "C" fn register_callback(callback: EventCallback) {
    // Store callback, invoke later
}
```

```csharp
// C# provides callback
[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
private static void OnEvent(InputEvent evt)
{
    // Handle event
}

public void RegisterCallback()
{
    unsafe
    {
        NativeMethods.register_callback(&OnEvent);
    }
}
```

## 7.6 Resource Handle Pattern

```rust
// Rust uses opaque handles
#[repr(C)]
pub struct TextureHandle(u32);

static NEXT_TEXTURE_ID: AtomicU32 = AtomicU32::new(1);
static TEXTURES: Mutex<HashMap<u32, Texture>> = Mutex::new(HashMap::new());

#[no_mangle]
pub extern "C" fn texture_create() -> TextureHandle {
    let id = NEXT_TEXTURE_ID.fetch_add(1, Ordering::Relaxed);
    let texture = Texture::new();
    TEXTURES.lock().unwrap().insert(id, texture);
    TextureHandle(id)
}

#[no_mangle]
pub extern "C" fn texture_destroy(handle: TextureHandle) {
    TEXTURES.lock().unwrap().remove(&handle.0);
}
```

```csharp
// C# native bindings (Engine.Framework.Native project - INTERNAL)
// Uses LibraryImport for better performance and AOT support
internal static partial class NativeMethods
{
    // Struct layout MUST match Rust's #[repr(C)] exactly
    // Use LayoutKind.Explicit with FieldOffset for guaranteed compatibility
    [StructLayout(LayoutKind.Explicit)]
    internal struct TextureHandle
    {
        [FieldOffset(0)]
        internal uint value;
    }
    
    [LibraryImport(DllName, EntryPoint = "texture_create")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial TextureHandle texture_create(/* ... */);
    
    [LibraryImport(DllName, EntryPoint = "texture_destroy")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int texture_destroy(TextureHandle handle);
}

// C# public wrapper (Engine.Framework project - PUBLIC)
public class Texture : IDisposable
{
    internal uint Id { get; }
    
    public Texture(string path)
    {
        Id = NativeMethods.texture_create(/* ... */).value;
    }
    
    public void Dispose()
    {
        NativeMethods.texture_destroy(new TextureHandle { value = Id });
    }
}
```

**Encapsulation Pattern**: Native bindings are in `Engine.Framework.Native` (internal), public API is in `Engine.Framework` (public). Applications reference only the public API project.

**Memory Layout**: Note the use of `LayoutKind.Explicit` with `[FieldOffset]` attributes. This guarantees the C# struct layout matches Rust's `#[repr(C)]` struct exactly. Never use `LayoutKind.Sequential` for FFI structs - it's not guaranteed to match C layout and can cause silent data corruption.
