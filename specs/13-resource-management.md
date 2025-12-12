# 13. Resource Management

## 13.1 Asset Loading

```csharp
public static class Resources
{
    private static readonly Dictionary<string, uint> _textureCache = new();
    
    public static Texture LoadTexture(string path)
    {
        if (_textureCache.TryGetValue(path, out var id))
        {
            return new Texture(id);
        }
        
        var bytes = Encoding.UTF8.GetBytes(path);
        unsafe
        {
            fixed (byte* ptr = bytes)
            {
                id = NativeMethods.texture_load(ptr, (nuint)bytes.Length);
            }
        }
        
        _textureCache[path] = id;
        return new Texture(id);
    }
    
    public static void UnloadTexture(string path)
    {
        if (_textureCache.TryGetValue(path, out var id))
        {
            NativeMethods.texture_unload(id);
            _textureCache.Remove(path);
        }
    }
}
```

## 13.2 Resource Lifecycle

- **Texture Loading**: Rust decodes image, uploads to GPU, returns handle
- **Font Loading**: Rust rasterizes glyphs, creates atlas, returns handle
- **Resource Reuse**: C# caches handles to avoid reloading
- **Cleanup**: Explicit unload or automatic on application exit

