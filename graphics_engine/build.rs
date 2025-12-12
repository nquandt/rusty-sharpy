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
    
    println!("cargo:rerun-if-changed=src/lib.rs");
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
    
    result
}

