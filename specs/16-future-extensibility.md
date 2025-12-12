# 16. Future Extensibility

## 16.1 3D Rendering Extension

The architecture is designed to support 3D with minimal changes:

**Rust Side:**

```rust
// Add 3D command types
pub const COMMAND_MESH: u32 = 10;
pub const COMMAND_LINE_3D: u32 = 11;

#[repr(C)]
pub struct MeshData {
    pub mesh_id: u32,
    pub transform: Mat4x4,
    pub material_id: u32,
}

// Add camera functions
#[no_mangle]
pub extern "C" fn camera_set_perspective(/* ... */) {}

#[no_mangle]
pub extern "C" fn camera_set_view(/* ... */) {}
```

**C# Side:**

```csharp
public class Renderer3D : Renderer
{
    public void DrawMesh(Mesh mesh, Transform transform, Material material)
    {
        // Write COMMAND_MESH to buffer
    }
}

public abstract class Scene3D : Scene
{
    protected Camera Camera { get; }
    protected abstract void OnRender3D(Renderer3D renderer);
}
```

## 16.2 Plugin System

```csharp
public interface IEnginePlugin
{
    void OnLoad(GameApplication app);
    void OnUpdate(float deltaTime);
    void OnUnload();
}

public class GameApplication
{
    private List<IEnginePlugin> _plugins = new();
    
    public void AddPlugin(IEnginePlugin plugin)
    {
        _plugins.Add(plugin);
        plugin.OnLoad(this);
    }
}
```

## 16.3 Custom Shaders

```rust
#[no_mangle]
pub extern "C" fn shader_compile(
    vertex_src: *const u8,
    vertex_len: usize,
    fragment_src: *const u8,
    fragment_len: usize,
) -> u32 {
    // Compile shader, return handle
}
```

```csharp
public class CustomShader : IDisposable
{
    public uint Id { get; }
    
    public CustomShader(string vertexSrc, string fragmentSrc)
    {
        Id = Shaders.Compile(vertexSrc, fragmentSrc);
    }
}
```

