# 18. Appendices

## 18.1 Key Decisions

| Decision | Rationale |
|----------|-----------|
| Rust for kernel | Cross-platform, safe, high-performance |
| C# for framework | Developer-friendly, productive, .NET ecosystem |
| wgpu for graphics | Modern, cross-platform, Vulkan/Metal/DX12 |
| Command buffer pattern | Minimal FFI, batching, zero-copy |
| C# owns game loop | Flexibility, idiomatic, extensible |
| LibraryImport | Modern, AOT-friendly, performant (preferred over DllImport) |

## 18.2 References

- [winit documentation](https://docs.rs/winit)
- [wgpu documentation](https://docs.rs/wgpu)
- [csbindgen repository](https://github.com/Cysharp/csbindgen)
- [LibraryImport documentation](https://learn.microsoft.com/en-us/dotnet/standard/native-interop/pinvoke-source-generation)
- [Rust FFI guide](https://doc.rust-lang.org/nomicon/ffi.html)

## 18.3 Example Projects

### Flappy Bird Clone

```csharp
class FlappyBird : GameApplication
{
    protected override void OnInitialize()
    {
        var window = CreateWindow("Flappy Bird", 800, 600);
        window.SetScene(new GameScene());
    }
}

class GameScene : Scene
{
    private Bird _bird;
    private List<Pipe> _pipes;
    private int _score;
    
    protected override void OnLoad()
    {
        _bird = new Bird { Position = new Vector2(100, 300) };
        _pipes = new List<Pipe>();
    }
    
    public override void OnUpdate(float deltaTime)
    {
        _bird.Update(deltaTime);
        UpdatePipes(deltaTime);
        CheckCollisions();
    }
    
    public override void OnRender(Renderer renderer)
    {
        renderer.Clear(Color.SkyBlue);
        _bird.Draw(renderer);
        foreach (var pipe in _pipes)
            pipe.Draw(renderer);
        renderer.DrawText($"Score: {_score}", 10, 10, 32, Color.White);
    }
}
```

## 18.4 Performance Benchmarks

Target metrics for final release:

| Scenario | Draw Calls | Frame Time | Memory |
|----------|-----------|------------|--------|
| Empty scene | 0 | < 1ms | 1 MB |
| 1000 rectangles | 1 | < 2ms | 1 MB |
| 1000 sprites (10 textures) | 10 | < 3ms | 5 MB |
| Complex scene (mixed) | 50 | < 5ms | 10 MB |

## 18.5 Testing Strategy

```csharp
// Unit tests (C#)
[Fact]
public void Renderer_DrawRectangle_AddsCommandToBuffer()
{
    // Arrange
    var context = CreateTestContext();
    using var renderer = new Renderer(context);
    
    // Act
    renderer.DrawRectangle(10, 20, 100, 50, Color.Red);
    
    // Assert
    Assert.Equal(1, context->command_count);
    Assert.Equal(CommandType.Rectangle, context->commands[0].Type);
}
```

```rust
// Integration tests (Rust) - tests/integration_tests.rs
// These test the public FFI API as external users would
use graphics_engine::{window_create, WindowConfig, ERROR_SUCCESS};

#[test]
fn test_window_creation() {
    let config = WindowConfig {
        title: b"Test\0".as_ptr(),
        title_len: 4,
        width: 800,
        height: 600,
        resizable: true,
        vsync: true,
    };
    
    let handle = window_create(config);
    assert_ne!(handle.value, 0);
}

#[test]
fn test_struct_layout_compatibility() {
    // Verify struct sizes match C# definitions
    assert_eq!(std::mem::size_of::<WindowConfig>(), expected_size);
}
```

```rust
// Unit tests (Rust) - src/lib.rs or src/module.rs
// These test internal implementation details
#[cfg(test)]
mod tests {
    use super::*;
    
    #[test]
    fn test_internal_helper_function() {
        // Test private implementation details
    }
}
```

## 18.6 csbindgen Type Marshalling Reference

This section provides a comprehensive reference for how Rust types map to C# types when using csbindgen for FFI bindings generation.

### Type Mapping Table

| Rust | C# |
| ---- | -- |
| `i8` | `sbyte` |
| `i16` | `short` |
| `i32` | `int` |
| `i64` | `long` |
| `i128` | `Int128` |
| `isize` | `nint` |
| `u8` | `byte` |
| `u16` | `ushort` |
| `u32` | `uint` |
| `u64` | `ulong` |
| `u128` | `UInt128` |
| `usize` | `nuint` |
| `f32` | `float` |
| `f64` | `double` |
| `bool` | `[MarshalAs(UnmanagedType.U1)]bool` |
| `char` | `uint` |
| `()` | `void` |
| `c_char` | `byte` |
| `c_schar` | `sbyte` |
| `c_uchar` | `byte` |
| `c_short` | `short` |
| `c_ushort` | `ushort` |
| `c_int` | `int` |
| `c_uint` | `uint` |
| `c_long` | `CLong` |
| `c_ulong` | `CULong` |
| `c_longlong` | `long` |
| `c_ulonglong` | `ulong` |
| `c_float` | `float` |
| `c_double` | `double` |
| `c_void` | `void` |
| `CString` | `sbyte` |
| `NonZeroI8` | `sbyte` |
| `NonZeroI16` | `short` |
| `NonZeroI32` | `int` |
| `NonZeroI64` | `long` |
| `NonZeroI128` | `Int128` |
| `NonZeroIsize` | `nint` |
| `NonZeroU8` | `byte` |
| `NonZeroU16` | `ushort` |
| `NonZeroU32` | `uint` |
| `NonZeroU64` | `ulong` |
| `NonZeroU128` | `UInt128` |
| `NonZeroUsize` | `nuint` |
| `#[repr(C)]Struct` | `[StructLayout(LayoutKind.Sequential)]Struct` |
| `#[repr(C)]Union` | `[StructLayout(LayoutKind.Explicit)]Struct` |
| `#[repr(u*/i*)]Enum` | `Enum` |
| [bitflags!](https://crates.io/crates/bitflags) | `[Flags]Enum` |
| `extern "C" fn` | `delegate* unmanaged[Cdecl]<>` or `Func<>/Action<>` |
| `Option<extern "C" fn>` | `delegate* unmanaged[Cdecl]<>` or `Func<>/Action<>` |
| `*mut T` | `T*` |
| `*const T` | `T*` |
| `*mut *mut T` | `T**` |
| `*const *const T` | `T**` |
| `*mut *const T` | `T**` |
| `*const *mut T` | `T**` |
| `&T` | `T*` |
| `&mut T` | `T*` |
| `&&T` | `T**` |
| `&*mut T` | `T**` |
| `NonNull<T>` | `T*` |
| `Box<T>` | `T*` |

### Important Notes

**Marshalling Philosophy**: csbindgen is designed to return primitives that do not cause marshalling. It is better to convert from pointers to `Span` yourself than to do the conversion implicitly and in a black box. This aligns with recent .NET trends, such as the addition of [DisableRuntimeMarshalling](https://learn.microsoft.com/en-us/dotnet/api/system.runtime.compilerservices.disableruntimemarshallingattribute) from .NET 7.

**Older C# Versions**: Older C# versions do not support `nint` and `nuint`. You can use `csharp_use_nint_types` to use `IntPtr` and `UIntPtr` in their place:

```rust
csbindgen::Builder::default()
    .input_extern_file("lib.rs")
    .csharp_dll_name("nativelib")
    .generate_csharp_file("../dotnet/NativeMethods.g.cs")
    .csharp_use_nint_types(false)
    .unwrap();
```

**CLong and CULong**: `c_long` and `c_ulong` will convert to [CLong](https://learn.microsoft.com/en-us/dotnet/api/system.runtime.interopservices.clong), [CULong](https://learn.microsoft.com/en-us/dotnet/api/system.runtime.interopservices.culong) struct after .NET 6. If you want to convert in Unity, you will need a shim:

```csharp
// Currently Unity is .NET Standard 2.1 so does not exist CLong and CULong
namespace System.Runtime.InteropServices
{
    internal struct CLong
    {
        public int Value; // #if Windows = int, Unix x32 = int, Unix x64 = long
    }

    internal struct CULong
    {
        public uint Value; // #if Windows = uint, Unix x32 = uint, Unix x64 = ulong
    }
}
```

### Struct Marshalling

csbindgen supports `Struct`, you can define `#[repr(C)]` struct on method parameter or return value.

**Rust:**
```rust
#[repr(C)]
pub struct MyVector3 {
    pub x: f32,
    pub y: f32,
    pub z: f32,
}

#[no_mangle]
pub extern "C" fn pass_vector3(v3: MyVector3) {
    println!("{}, {}, {}", v3.x, v3.y, v3.z);
}
```

**Generated C#:**
```csharp
[StructLayout(LayoutKind.Sequential)]
internal unsafe partial struct MyVector3
{
    public float x;
    public float y;
    public float z;
}
```

**Tuple Structs**: Also supports tuple struct, it will generate `Item*` fields in C#.

```rust
#[repr(C)]
pub struct MyIntVec3(i32, i32, i32);
```

```csharp
[StructLayout(LayoutKind.Sequential)]
internal unsafe partial struct MyIntVec3
{
    public int Item1;
    public int Item2;
    public int Item3;
}
```

**Unit Structs**: It also supports unit struct, but there is no C# struct that is synonymous with Rust's unit struct (0 byte), so it cannot be materialized. Instead of using `void*`, it is recommended to use typed pointers.

```rust
// 0-byte in Rust
#[repr(C)]
pub struct MyContext;
```

```csharp
// 1-byte in C#
[StructLayout(LayoutKind.Sequential)]
internal unsafe partial struct MyContext
{
}
```

### Union Marshalling

**Important**: While csbindgen supports unions, **we recommend using structs with all fields instead** for better C# compatibility and to avoid Copy trait issues. However, if you must use unions:

`Union` will generate `[FieldOffset(0)]` struct.

**Rust:**
```rust
#[repr(C)]
pub union MyUnion {
    pub foo: i32,
    pub bar: i64,
}

#[no_mangle]
pub extern "C" fn return_union() -> MyUnion {
    MyUnion { bar: 53 }
}
```

**Generated C#:**
```csharp
[StructLayout(LayoutKind.Explicit)]
internal unsafe partial struct MyUnion
{
    [FieldOffset(0)]
    public int foo;
    [FieldOffset(0)]
    public long bar;
}
```

**Our Approach**: In Rusty Sharpy, we use structs with all fields instead of unions:

```rust
#[repr(C)]
pub struct DrawCommandData {
    // Clear command fields
    pub clear_color: u32,
    
    // Rectangle command fields
    pub rect_x: f32,
    pub rect_y: f32,
    pub rect_width: f32,
    pub rect_height: f32,
    pub rect_color: u32,
    
    // Padding to ensure consistent size
    _padding: [u8; 8],
}
```

This approach:
- Avoids Copy trait issues with unions
- Is more straightforward for C# developers
- Still maintains efficient memory layout
- Works seamlessly with csbindgen

### Enum Marshalling

`#[repr(i*)]` or `#[repr(u*)]` defined `Enum` is supported.

**Rust:**
```rust
#[repr(u8)]
pub enum ByteEnum {
    A = 1,
    B = 2,
    C = 10,
}
```

**Generated C#:**
```csharp
internal enum ByteTest : byte
{
    A = 1,
    B = 2,
    C = 10,
}
```

### bitflags Enum Marshalling

csbindgen supports [bitflags](https://crates.io/crates/bitflags) crate.

**Rust:**
```rust
bitflags! {
    #[repr(C)]
    #[derive(Debug, Clone, Copy, PartialEq, Eq, PartialOrd, Ord, Hash)]
    struct EnumFlags: u32 {
        const A = 0b00000001;
        const B = 0b00000010;
        const C = 0b00000100;
        const ABC = Self::A.bits() | Self::B.bits() | Self::C.bits();
    }
}
```

**Generated C#:**
```csharp
[Flags]
internal enum EnumFlags : uint
{
    A = 0b00000001,
    B = 0b00000010,
    C = 0b00000100,
    ABC = A | B | C,
}
```

### Function Pointer Marshalling

You can receive, return function to/from C#.

**Rust:**
```rust
#[no_mangle]
pub extern "C" fn csharp_to_rust(cb: extern "C" fn(x: i32, y: i32) -> i32) {
    let sum = cb(10, 20); // invoke C# method
    println!("{sum}");
}

#[no_mangle]
pub extern "C" fn rust_to_csharp() -> extern fn(x: i32, y: i32) -> i32 {
    sum // return rust method
}

extern "C" fn sum(x:i32, y:i32) -> i32 {
    x + y
}
```

**Generated C# (default):**
```csharp
[DllImport(__DllName, EntryPoint = "csharp_to_rust", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
public static extern void csharp_to_rust(delegate* unmanaged[Cdecl]<int, int, int> cb);

[DllImport(__DllName, EntryPoint = "rust_to_csharp", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
public static extern delegate* unmanaged[Cdecl]<int, int, int> rust_to_csharp();
```

**Usage in C#:**
```csharp
// C# -> Rust, pass static UnmanagedCallersOnly method with `&`
[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
static int Sum(int x, int y) => x + y;

NativeMethods.csharp_to_rust(&Sum);

// Rust -> C#, get typed delegate*
var f = NativeMethods.rust_to_csharp();
var v = f(20, 30);
Console.WriteLine(v); // 50
```

**Nullable Callbacks**: Rust FFI supports `Option<fn>`, it can receive null pointer.

**Rust:**
```rust
#[no_mangle]
pub extern "C" fn nullable_callback_test(cb: Option<extern "C" fn(a: i32) -> i32>) -> i32 {
    match cb {
        Some(f) => f(100),
        None => -1,
    }
}
```

**C#:**
```csharp
var v = NativeMethods.nullable_callback_test(null); // -1
```

### Pointer Marshalling

Allocated Rust memory in heap can send to C# via pointer and `Box::into_raw` and `Box::from_raw`.

**Rust:**
```rust
#[no_mangle]
pub extern "C" fn create_context() -> *mut Context {
    let ctx = Box::new(Context { foo: true });
    Box::into_raw(ctx)
}

#[no_mangle]
pub extern "C" fn delete_context(context: *mut Context) {
    unsafe { Box::from_raw(context) };
}

#[repr(C)]
pub struct Context {
    pub foo: bool,
    pub bar: i32,
    pub baz: u64
}
```

**C#:**
```csharp
var context = NativeMethods.create_context();
// do anything...
NativeMethods.delete_context(context);
```

**Important**: Memory allocated in Rust must release in Rust and memory allocated in C# must release in C#.

**Null Pointers**: If you want to pass null-pointer, in rust side, convert to Option by `as_ref()`.

**Rust:**
```rust
#[no_mangle]
pub unsafe extern "C" fn null_pointer_test(p: *const u8) {
    let ptr = unsafe { p.as_ref() };
    match ptr {
        Some(p2) => print!("pointer address: {}", *p2),
        None => println!("null pointer!"),
    };
}
```

**C#:**
```csharp
// in C#, invoke by null.
NativeMethods.null_pointer_test(null);
```

### String and Array Marshalling

Rust's String, Array(Vec) and C#'s String, Array are different things. Since they cannot be shared, pass them with a pointer and handle them with slice(Span) or materialize them if necessary.

**CString (null-terminated)**: `CString` is null-terminated string. It can send by `*mut c_char` and received as `byte*` in C#.

**Rust:**
```rust
#[no_mangle]
pub extern "C" fn alloc_c_string() -> *mut c_char {
    let str = CString::new("foo bar baz").unwrap();
    str.into_raw()
}

#[no_mangle]
pub unsafe extern "C" fn free_c_string(str: *mut c_char) {
    unsafe { CString::from_raw(str) };
}
```

**C#:**
```csharp
// null-terminated `byte*` or sbyte* can materialize by new String()
var cString = NativeMethods.alloc_c_string();
var str = new String((sbyte*)cString);
NativeMethods.free_c_string(cString);
```

**ByteBuffer Pattern**: For passing `Vec<>` to C#, use a `ByteBuffer` pattern:

**Rust:**
```rust
#[repr(C)]
pub struct ByteBuffer {
    ptr: *mut u8,
    length: i32,
    capacity: i32,
}

impl ByteBuffer {
    pub fn from_vec(bytes: Vec<u8>) -> Self {
        let length = i32::try_from(bytes.len()).expect("buffer length cannot fit into a i32.");
        let capacity = i32::try_from(bytes.capacity()).expect("buffer capacity cannot fit into a i32.");
        let mut v = std::mem::ManuallyDrop::new(bytes);
        Self {
            ptr: v.as_mut_ptr(),
            length,
            capacity,
        }
    }

    pub fn destroy_into_vec(self) -> Vec<u8> {
        if self.ptr.is_null() {
            vec![]
        } else {
            let capacity: usize = self.capacity.try_into().expect("buffer capacity negative or overflowed");
            let length: usize = self.length.try_into().expect("buffer length negative or overflowed");
            unsafe { Vec::from_raw_parts(self.ptr, length, capacity) }
        }

    }

    pub fn destroy(self) {
        drop(self.destroy_into_vec());
    }
}
```

**C# Extension:**
```csharp
partial struct ByteBuffer
{
    public unsafe Span<byte> AsSpan()
    {
        return new Span<byte>(ptr, length);
    }

    public unsafe Span<T> AsSpan<T>()
    {
        return MemoryMarshal.CreateSpan(ref Unsafe.AsRef<T>(ptr), length / Unsafe.SizeOf<T>());
    }
}
```

**C# to Rust**: C# to Rust would be a bit simpler to send, just pass `byte*` and length. In Rust, use `std::slice::from_raw_parts` to create slice.

**Rust:**
```rust
#[no_mangle]
pub unsafe extern "C" fn csharp_to_rust_string(utf16_str: *const u16, utf16_len: i32) {
    let slice = std::slice::from_raw_parts(utf16_str, utf16_len as usize);
    let str = String::from_utf16(slice).unwrap();
    println!("{}", str);
}

#[no_mangle]
pub unsafe extern "C" fn csharp_to_rust_utf8(utf8_str: *const u8, utf8_len: i32) {
    let slice = std::slice::from_raw_parts(utf8_str, utf8_len as usize);
    let str = String::from_utf8_unchecked(slice.to_vec());
    println!("{}", str);
}

#[no_mangle]
pub unsafe extern "C" fn csharp_to_rust_bytes(bytes: *const u8, len: i32) {
    let slice = std::slice::from_raw_parts(bytes, len as usize);
    let vec = slice.to_vec();
    println!("{:?}", vec);
}
```

**C#:**
```csharp
var str = "foobarbaz:あいうえお"; // ENG:JPN(Unicode, testing for UTF16)
fixed (char* p = str)
{
    NativeMethods.csharp_to_rust_string((ushort*)p, str.Length);
}

var str2 = Encoding.UTF8.GetBytes("あいうえお:foobarbaz");
fixed (byte* p = str2)
{
    NativeMethods.csharp_to_rust_utf8(p, str2.Length);
}

var bytes = new byte[] { 1, 10, 100, 255 };
fixed (byte* p = bytes)
{
    NativeMethods.csharp_to_rust_bytes(p, bytes.Length);
}
```

### Best Practices for Rusty Sharpy

1. **Prefer Structs Over Unions**: Use structs with all fields instead of unions for better C# compatibility and to avoid Copy trait issues.

2. **Use Explicit Layout**: Always use `[StructLayout(LayoutKind.Explicit)]` with `[FieldOffset]` in C# to guarantee compatibility with Rust's `#[repr(C)]`.

3. **Avoid Marshalling Overhead**: csbindgen returns primitives that don't cause marshalling. Convert from pointers to `Span` yourself for better performance.

4. **Memory Ownership**: Clearly document and follow memory ownership rules - Rust allocates, Rust frees; C# allocates, C# frees.

5. **String Handling**: Use UTF-8 encoded strings with `*const u8` + length pattern for cross-platform compatibility.

6. **Error Handling**: Return error codes (`i32`) from FFI functions, never panic across FFI boundaries.

