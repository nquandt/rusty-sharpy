# 7. FFI Boundary Design

## 7.1 FFI Design Principles

1. **Type Safety**: Use repr(C) in Rust, StructLayout(Sequential) in C#
2. **Blittable Types**: Prefer primitives (f32, i32, u32) over complex types
3. **Error Handling**: Return error codes, never throw exceptions across FFI
4. **Memory Ownership**: Caller allocates, callee uses, caller frees
5. **String Handling**: Pass as `*const u8` + length, UTF-8 encoded
6. **Callbacks**: Use function pointers with `extern "C"` ABI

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
| `#[repr(C)] struct` | `[StructLayout(Sequential)]` | FFI-safe |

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
        Id = NativeMethods.texture_create(/* ... */).Value;
    }
    
    public void Dispose()
    {
        NativeMethods.texture_destroy(new TextureHandle(Id));
    }
}
```

**Encapsulation Pattern**: Native bindings are in `Engine.Framework.Native` (internal), public API is in `Engine.Framework` (public). Applications reference only the public API project.

