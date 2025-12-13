use csbindgen::Builder;
use std::env;
use std::path::PathBuf;
use std::fs;

fn main() {
    // Generate to both OUT_DIR (for cargo) and a fixed location (for C# project)
    let out_dir = PathBuf::from(env::var("OUT_DIR").unwrap());
    let workspace_root = PathBuf::from(env::var("CARGO_MANIFEST_DIR").unwrap())
        .parent()
        .unwrap()
        .to_path_buf();
    let generated_dir = workspace_root.join("Engine.Framework.Native").join("Generated");
    
    // Create Generated directory if it doesn't exist
    std::fs::create_dir_all(&generated_dir).unwrap();
    
    let converted_file = generated_dir.join("NativeMethods.LibraryImport.g.cs");
    
    // Generate DllImport version temporarily (needed for conversion)
    // csbindgen scans lib.rs which contains all types and FFI function declarations
    let temp_dllimport_file = out_dir.join("NativeMethods.temp.g.cs");
    Builder::default()
        .input_extern_file("src/lib.rs")
        .csharp_dll_name("graphics_engine")
        .csharp_namespace("Engine.Framework.Native")
        .csharp_class_name("NativeMethods")
        .csharp_class_accessibility("internal")
        .generate_csharp_file(&temp_dllimport_file)
        .unwrap();
    
    // Convert DllImport to LibraryImport
    let content = fs::read_to_string(&temp_dllimport_file).unwrap();
    let converted = convert_to_library_import(&content);
    fs::write(&converted_file, converted).unwrap();
    
    // Track all source files that affect bindings
    println!("cargo:rerun-if-changed=src/lib.rs");
    println!("cargo:rerun-if-changed=src/window.rs");
    println!("cargo:rerun-if-changed=src/texture.rs");
    println!("cargo:warning=Generated LibraryImport bindings: {}", converted_file.display());
}

/// Converts csbindgen-generated DllImport bindings to LibraryImport bindings
fn convert_to_library_import(content: &str) -> String {
    use regex::Regex;
    
    let mut result = content.to_string();
    
    // 1. Add using statements for LibraryImport (preserve existing ones)
    // csbindgen generates: using System; and using System.Runtime.InteropServices;
    // We need to add: using System.Runtime.InteropServices.Marshalling; and using System.Runtime.CompilerServices;
    
    // First ensure we have System.Runtime.InteropServices (should already be there from csbindgen)
    // Then add Marshalling namespace after InteropServices
    if !result.contains("using System.Runtime.InteropServices.Marshalling") {
        let interop_regex = Regex::new(r"(using System\.Runtime\.InteropServices;)\s*\n").unwrap();
        result = interop_regex.replace(&result, "$1\nusing System.Runtime.InteropServices.Marshalling;\n").to_string();
    }
    
    // Add CompilerServices namespace after Marshalling (or after InteropServices if Marshalling wasn't added)
    if !result.contains("using System.Runtime.CompilerServices") {
        if result.contains("using System.Runtime.InteropServices.Marshalling") {
            let marshalling_regex = Regex::new(r"(using System\.Runtime\.InteropServices\.Marshalling;)\s*\n").unwrap();
            result = marshalling_regex.replace(&result, "$1\nusing System.Runtime.CompilerServices;\n").to_string();
        } else {
            // Fallback: add after InteropServices if Marshalling wasn't found
            let interop_regex = Regex::new(r"(using System\.Runtime\.InteropServices;)\s*\n").unwrap();
            result = interop_regex.replace(&result, "$1\nusing System.Runtime.CompilerServices;\n").to_string();
        }
    }
    
    // 2. Replace DllImport with LibraryImport + UnmanagedCallConv
    // Pattern: [DllImport(__DllName, EntryPoint = "name", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    //         [return: MarshalAs(...)] (optional)
    //         internal static extern ReturnType MethodName(...);
    // To: [LibraryImport(DllName, EntryPoint = "name")]
    //     [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    //     [return: MarshalAs(...)] (if present)
    //     internal static partial ReturnType MethodName(...);
    
    // First, handle methods with [return: MarshalAs(...)]
    let dllimport_with_marshal_pattern = r#"\[DllImport\(__DllName,\s+EntryPoint\s*=\s*"([^"]+)",\s+CallingConvention\s*=\s*CallingConvention\.Cdecl,\s+ExactSpelling\s*=\s*true\)\]\s+(\[return:\s+MarshalAs\([^\]]+\)\])\s+internal static extern\s+([^;]+);"#;
    let dllimport_with_marshal_regex = Regex::new(dllimport_with_marshal_pattern).unwrap();
    result = dllimport_with_marshal_regex.replace_all(&result, 
        r#"[LibraryImport(DllName, EntryPoint = "$1")]
        [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        $2
        internal static partial $3;"#
    ).to_string();
    
    // Then handle methods without [return: MarshalAs(...)]
    let dllimport_pattern = r#"\[DllImport\(__DllName,\s+EntryPoint\s*=\s*"([^"]+)",\s+CallingConvention\s*=\s*CallingConvention\.Cdecl,\s+ExactSpelling\s*=\s*true\)\]\s+internal static extern\s+([^;]+);"#;
    let dllimport_regex = Regex::new(dllimport_pattern).unwrap();
    result = dllimport_regex.replace_all(&result, 
        r#"[LibraryImport(DllName, EntryPoint = "$1")]
        [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
        internal static partial $2;"#
    ).to_string();
    
    // 4. Replace all occurrences of __DllName with DllName
    result = result.replace("__DllName", "DllName");
    
    // 5. Add missing constants that csbindgen doesn't generate
    // These need to be added inside the NativeMethods class
    if !result.contains("const int ERROR_SUCCESS") {
        // Find the DllName constant and add error codes after it
        let dllname_regex = Regex::new("(const string DllName = \"[^\"]+\";)\\s*\\n\\s*\\n").unwrap();
        result = dllname_regex.replace(&result, 
            r#"$1

        // Error codes
        internal const int ERROR_SUCCESS = 0;
        internal const int ERROR_INVALID_PARAMETER = -1;
        internal const int ERROR_INVALID_HANDLE = -2;
        internal const int ERROR_FAILED = -3;
        
        // Command types
        internal const uint COMMAND_CLEAR = 0;
        internal const uint COMMAND_RECTANGLE = 1;
        internal const uint COMMAND_LINE = 2;
        internal const uint COMMAND_TEXT = 3;
        
        // Event types
        internal const uint EVENT_KEY = 1;
        internal const uint EVENT_MOUSE_BUTTON = 2;
        internal const uint EVENT_MOUSE_MOTION = 3;
        internal const uint EVENT_MOUSE_WHEEL = 4;
        internal const uint EVENT_WINDOW = 5;
        
        
"#
        ).to_string();
    }
    
    // 5. Update the auto-generated comment to mention LibraryImport conversion
    result = result.replace(
        "// This code is generated by csbindgen.",
        "// This code is generated by csbindgen and automatically converted from DllImport to LibraryImport."
    );
    
    // 6. Add DisableRuntimeMarshalling attribute at the top level (before namespace)
    // This is required for LibraryImport when using custom structs
    if !result.contains("DisableRuntimeMarshalling") {
        // Insert after using statements, before namespace
        let before_namespace_regex = Regex::new(r"(using[^;]+;\s*\n)+\n(namespace)").unwrap();
        result = before_namespace_regex.replace(&result, 
            "$1\n[assembly: System.Runtime.CompilerServices.DisableRuntimeMarshalling]\n\n$2"
        ).to_string();
    }
    
    // 7. Convert Sequential layouts to Explicit layouts with FieldOffset for C-compatible layout
    // This is critical for FFI struct compatibility
    result = convert_to_explicit_layout(&result);
    
    result
}

/// Converts StructLayout(LayoutKind.Sequential) to LayoutKind.Explicit with FieldOffset attributes
/// This ensures C-compatible memory layout matching Rust's #[repr(C)]
fn convert_to_explicit_layout(content: &str) -> String {
    use regex::Regex;
    
    let mut result = content.to_string();
    
    // Convert DrawCommandData struct
    // Rust #[repr(C)] layout on 64-bit:
    //   clear_color: u32 (4 bytes) at offset 0
    //   rect_x: f32 (4 bytes) at offset 4
    //   rect_y: f32 (4 bytes) at offset 8
    //   rect_width: f32 (4 bytes) at offset 12
    //   rect_height: f32 (4 bytes) at offset 16
    //   rect_color: u32 (4 bytes) at offset 20
    //   text_x: f32 (4 bytes) at offset 24
    //   text_y: f32 (4 bytes) at offset 28
    //   text_size: f32 (4 bytes) at offset 32
    //   text_color: u32 (4 bytes) at offset 36
    //   [padding: 4 bytes] to align text_ptr to 8-byte boundary
    //   text_ptr: *const u8 (8 bytes) at offset 40 (40 % 8 == 0, so no padding needed actually)
    //   text_len: usize (8 bytes) at offset 48
    // Total: 56 bytes
    // Match DrawCommandData struct with ALL fields (including line_* and sprite_* fields)
    // Use a more flexible pattern that matches the struct regardless of exact whitespace
    let drawcommanddata_pattern = r#"(?s)\[StructLayout\(LayoutKind\.Sequential\)\]\s+internal unsafe partial struct DrawCommandData\s+\{[^}]+\}"#;
    let drawcommanddata_replacement = r#"[StructLayout(LayoutKind.Explicit)]
    internal unsafe partial struct DrawCommandData
    {
        [FieldOffset(0)]
        public uint clear_color;
        
        [FieldOffset(4)]
        public float rect_x;
        [FieldOffset(8)]
        public float rect_y;
        [FieldOffset(12)]
        public float rect_width;
        [FieldOffset(16)]
        public float rect_height;
        [FieldOffset(20)]
        public uint rect_color;
        
        [FieldOffset(24)]
        public float line_x1;
        [FieldOffset(28)]
        public float line_y1;
        [FieldOffset(32)]
        public float line_x2;
        [FieldOffset(36)]
        public float line_y2;
        [FieldOffset(40)]
        public float line_thickness;
        [FieldOffset(44)]
        public uint line_color;
        
        [FieldOffset(48)]
        public float sprite_x;
        [FieldOffset(52)]
        public float sprite_y;
        [FieldOffset(56)]
        public float sprite_width;
        [FieldOffset(60)]
        public float sprite_height;
        [FieldOffset(64)]
        public uint sprite_texture_id;
        [FieldOffset(68)]
        public float sprite_source_x;
        [FieldOffset(72)]
        public float sprite_source_y;
        [FieldOffset(76)]
        public float sprite_source_width;
        [FieldOffset(80)]
        public float sprite_source_height;
        
        [FieldOffset(84)]
        public float text_x;
        [FieldOffset(88)]
        public float text_y;
        [FieldOffset(92)]
        public float text_size;
        [FieldOffset(96)]
        public uint text_color;
        [FieldOffset(104)]
        public byte* text_ptr;
        [FieldOffset(112)]
        public nuint text_len;
    }"#;
    let drawcommanddata_regex = Regex::new(drawcommanddata_pattern).unwrap();
    result = drawcommanddata_regex.replace_all(&result, drawcommanddata_replacement).to_string();
    
    // Convert DrawCommand struct
    // Following Rust's #[repr(C)] layout algorithm (see https://doc.rust-lang.org/reference/type-layout.html#the-c-representation):
    // 1. Start with offset 0
    // 2. command_type (u32): align 4, size 4
    //    - Current offset (0) is multiple of 4? Yes, so offset = 0
    //    - Place field at offset 0, advance to offset 4
    // 3. data (DrawCommandData): align 8 (contains pointers), size 56
    //    - Current offset (4) is multiple of 8? No, add 4 bytes padding
    //    - Place field at offset 8, advance to offset 64
    // 4. Struct alignment = max(4, 8) = 8
    // 5. Struct size = 64 (already multiple of 8)
    // Result: command_type at offset 0, data at offset 8, total size 64 bytes
    let drawcommand_pattern = r#"(?s)\[StructLayout\(LayoutKind\.Sequential\)\]\s+internal unsafe partial struct DrawCommand\s+\{\s+///.*?public uint command_type;\s+///.*?public DrawCommandData data;\s+\}"#;
    let drawcommand_replacement = r#"[StructLayout(LayoutKind.Explicit)]
    internal unsafe partial struct DrawCommand
    {
        [FieldOffset(0)]
        public uint command_type;
        [FieldOffset(8)]
        public DrawCommandData data;
    }"#;
    let drawcommand_regex = Regex::new(drawcommand_pattern).unwrap();
    result = drawcommand_regex.replace_all(&result, drawcommand_replacement).to_string();
    
    result
}

