# 6. C# Framework Layer

## 6.1 Project Structure

**Encapsulation Pattern**: Native bindings MUST be in a separate project with `internal` visibility. The public API project references the native project but exposes only safe abstractions.

```
Engine.Framework.Native/          # Internal bindings project
├── Generated/
│   └── NativeMethods.g.cs        # Auto-generated, INTERNAL only
└── Engine.Framework.Native.csproj

Engine.Framework/                  # Public API project
├── Core/
│   ├── GameApplication.cs         # Base application class (PUBLIC)
│   ├── Window.cs                  # Window wrapper (PUBLIC)
│   ├── Scene.cs                   # Scene base class (PUBLIC)
│   └── GameTime.cs                # Delta time management (PUBLIC)
├── Graphics/
│   ├── Renderer.cs                # 2D drawing API (PUBLIC)
│   ├── Camera.cs                  # Camera system (PUBLIC)
│   ├── Color.cs                   # Color utilities (PUBLIC)
│   └── Texture.cs                 # Texture wrapper (PUBLIC)
├── Input/
│   ├── InputManager.cs            # Input state tracking (PUBLIC)
│   ├── Keyboard.cs                # Keyboard input (PUBLIC)
│   └── Mouse.cs                   # Mouse input (PUBLIC)
├── Math/
│   ├── Vector2.cs                 # 2D vector (PUBLIC)
│   ├── Rectangle.cs               # Rectangle struct (PUBLIC)
│   └── Transform2D.cs             # 2D transform (PUBLIC)
├── Resources/
│   ├── ResourceManager.cs         # Asset loading (PUBLIC)
│   ├── TextureAtlas.cs             # Sprite sheet support (PUBLIC)
│   └── Font.cs                     # Font wrapper (PUBLIC)
└── Engine.Framework.csproj        # References Engine.Framework.Native

YourApp/                            # Application project
├── Program.cs
└── YourApp.csproj                 # References Engine.Framework only
```

**Key Principles:**
1. `Engine.Framework.Native` contains all FFI bindings as `internal`
2. `Engine.Framework` provides public safe wrappers
3. Applications reference only `Engine.Framework`, never `Engine.Framework.Native`
4. This ensures unsafe code is never directly accessible

## 6.2 GameApplication (Core Abstraction)

```csharp
namespace Engine.Framework;

/// <summary>
/// Base class for all applications using the graphics engine.
/// Manages the main game loop and window lifecycle.
/// </summary>
public abstract class GameApplication : IDisposable
{
    private readonly List<Window> _windows = new();
    private readonly Dictionary<uint, Window> _windowMap = new();
    private readonly Stopwatch _frameTimer = Stopwatch.StartNew();
    private float _lastFrameTime;
    
    /// <summary>
    /// Gets whether the application is currently running.
    /// </summary>
    protected bool Running { get; private set; }
    
    /// <summary>
    /// Gets the collection of all windows.
    /// </summary>
    protected IReadOnlyList<Window> Windows => _windows;
    
    // ========================================================================
    // LIFECYCLE METHODS - Override these in your game
    // ========================================================================
    
    /// <summary>
    /// Called once when the application starts.
    /// Create windows and load resources here.
    /// </summary>
    protected virtual void OnInitialize() { }
    
    /// <summary>
    /// Called every frame. Implement game logic here.
    /// </summary>
    /// <param name="deltaTime">Time since last frame in seconds</param>
    protected virtual void OnUpdate(float deltaTime) { }
    
    /// <summary>
    /// Called once when the application shuts down.
    /// Cleanup resources here.
    /// </summary>
    protected virtual void OnShutdown() { }
    
    // ========================================================================
    // WINDOW MANAGEMENT
    // ========================================================================
    
    /// <summary>
    /// Creates a new window with the specified configuration.
    /// </summary>
    protected Window CreateWindow(
        string title,
        int width,
        int height,
        bool resizable = true,
        bool vsync = true)
    {
        var window = new Window(title, width, height, resizable, vsync);
        _windows.Add(window);
        _windowMap[window.Id] = window;
        return window;
    }
    
    /// <summary>
    /// Destroys a window and removes it from the application.
    /// </summary>
    protected void DestroyWindow(Window window)
    {
        _windows.Remove(window);
        _windowMap.Remove(window.Id);
        window.Dispose();
    }
    
    // ========================================================================
    // MAIN LOOP - Can be overridden for custom behavior
    // ========================================================================
    
    /// <summary>
    /// Main game loop. Override to customize timing, frame skipping, etc.
    /// </summary>
    public virtual void Run()
    {
        Initialize();
        
        while (Running)
        {
            var deltaTime = CalculateDeltaTime();
            
            PollEvents();
            Update(deltaTime);
            RenderAll();
        }
        
        Shutdown();
    }
    
    /// <summary>
    /// Stops the application, causing Run() to exit.
    /// </summary>
    public void Exit()
    {
        Running = false;
    }
    
    // ========================================================================
    // PROTECTED UTILITIES - Use these in custom Run() overrides
    // ========================================================================
    
    /// <summary>
    /// Polls input events for all windows.
    /// </summary>
    protected void PollEvents()
    {
        foreach (var window in _windows.ToArray())
        {
            if (!window.PollEvents())
            {
                // Window wants to close
                Running = false;
            }
        }
    }
    
    /// <summary>
    /// Updates all game logic.
    /// </summary>
    protected void Update(float deltaTime)
    {
        OnUpdate(deltaTime);
        
        foreach (var window in _windows)
        {
            window.Update(deltaTime);
        }
    }
    
    /// <summary>
    /// Renders all windows.
    /// </summary>
    protected void RenderAll()
    {
        foreach (var window in _windows)
        {
            window.Render();
        }
    }
    
    /// <summary>
    /// Calculates delta time since last frame.
    /// </summary>
    protected float CalculateDeltaTime()
    {
        var currentTime = _frameTimer.Elapsed.TotalSeconds;
        var deltaTime = (float)(currentTime - _lastFrameTime);
        _lastFrameTime = (float)currentTime;
        return deltaTime;
    }
    
    // ========================================================================
    // PRIVATE IMPLEMENTATION
    // ========================================================================
    
    protected GameApplication()
    {
        var result = NativeMethods.engine_initialize();
        if (result != 0)
        {
            throw new InvalidOperationException(
                "Failed to initialize graphics engine");
        }
    }
    
    private void Initialize()
    {
        Running = true;
        _frameTimer.Restart();
        OnInitialize();
    }
    
    private void Shutdown()
    {
        OnShutdown();
        
        foreach (var window in _windows.ToArray())
        {
            window.Dispose();
        }
        
        _windows.Clear();
        _windowMap.Clear();
    }
    
    public void Dispose()
    {
        if (Running)
        {
            Exit();
            Shutdown();
        }
        
        NativeMethods.engine_shutdown();
        GC.SuppressFinalize(this);
    }
}
```

## 6.3 Window Class

```csharp
namespace Engine.Framework;

/// <summary>
/// Represents a window that can display graphics.
/// </summary>
public sealed class Window : IDisposable
{
    private readonly WindowHandle _handle;
    private bool _disposed;
    
    /// <summary>
    /// Gets the unique identifier for this window.
    /// </summary>
    public uint Id { get; }
    
    /// <summary>
    /// Gets or sets the current scene being rendered.
    /// </summary>
    public Scene? CurrentScene { get; set; }
    
    /// <summary>
    /// Gets the input manager for this window.
    /// </summary>
    public InputManager Input { get; }
    
    /// <summary>
    /// Gets or sets the window title.
    /// </summary>
    public string Title
    {
        get => _title;
        set
        {
            _title = value;
            SetTitleNative(value);
        }
    }
    private string _title;
    
    /// <summary>
    /// Gets the window size.
    /// </summary>
    public (int Width, int Height) Size => GetSizeNative();
    
    internal Window(
        string title,
        int width,
        int height,
        bool resizable,
        bool vsync)
    {
        _title = title;
        
        unsafe
        {
            var titleBytes = Encoding.UTF8.GetBytes(title);
            fixed (byte* titlePtr = titleBytes)
            {
                var config = new WindowConfig
                {
                    title = titlePtr,
                    title_len = (nuint)titleBytes.Length,
                    width = (uint)width,
                    height = (uint)height,
                    resizable = resizable,
                    vsync = vsync
                };
                
                _handle = NativeMethods.window_create(config);
            }
        }
        
        if (_handle.Value == 0)
        {
            throw new InvalidOperationException("Failed to create window");
        }
        
        Id = _handle.Value;
        Input = new InputManager();
    }
    
    internal bool PollEvents()
    {
        unsafe
        {
            return NativeMethods.window_poll_events(
                _handle,
                &OnInputEventCallback);
        }
    }
    
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void OnInputEventCallback(InputEvent evt)
    {
        // Route to input manager
        // Implementation details...
    }
    
    internal void Update(float deltaTime)
    {
        CurrentScene?.OnUpdate(deltaTime);
    }
    
    internal unsafe void Render()
    {
        var ctx = NativeMethods.window_begin_frame(_handle);
        
        if (CurrentScene != null)
        {
            using var renderer = new Renderer(ctx);
            CurrentScene.OnRender(renderer);
        }
        
        NativeMethods.window_end_frame(_handle);
    }
    
    private unsafe void SetTitleNative(string title)
    {
        var bytes = Encoding.UTF8.GetBytes(title);
        fixed (byte* ptr = bytes)
        {
            NativeMethods.window_set_title(_handle, ptr, (nuint)bytes.Length);
        }
    }
    
    private unsafe (int Width, int Height) GetSizeNative()
    {
        uint width, height;
        NativeMethods.window_get_size(_handle, &width, &height);
        return ((int)width, (int)height);
    }
    
    public void Dispose()
    {
        if (_disposed) return;
        
        CurrentScene?.OnDetach(this);
        NativeMethods.window_destroy(_handle);
        
        _disposed = true;
        GC.SuppressFinalize(this);
    }
}
```

## 6.4 Scene Base Class

```csharp
namespace Engine.Framework;

/// <summary>
/// Base class for game scenes. A scene represents a distinct
/// state of the game (menu, gameplay, pause screen, etc.).
/// </summary>
public abstract class Scene
{
    /// <summary>
    /// Gets the window this scene is attached to.
    /// </summary>
    protected Window? Window { get; private set; }
    
    internal void OnAttach(Window window)
    {
        Window = window;
        OnLoad();
    }
    
    internal void OnDetach(Window window)
    {
        OnUnload();
        Window = null;
    }
    
    // ========================================================================
    // LIFECYCLE - Override these in your scenes
    // ========================================================================
    
    /// <summary>
    /// Called when the scene is first loaded.
    /// Load assets and initialize state here.
    /// </summary>
    protected virtual void OnLoad() { }
    
    /// <summary>
    /// Called when the scene is unloaded.
    /// Cleanup resources here.
    /// </summary>
    protected virtual void OnUnload() { }
    
    /// <summary>
    /// Called every frame. Update game logic here.
    /// </summary>
    public virtual void OnUpdate(float deltaTime) { }
    
    /// <summary>
    /// Called every frame. Issue draw calls here.
    /// </summary>
    public virtual void OnRender(Renderer renderer) { }
    
    /// <summary>
    /// Called when input events occur.
    /// </summary>
    public virtual void OnInput(InputEvent evt) { }
}
```

## 6.5 Renderer (High-Level Drawing API)

```csharp
namespace Engine.Framework.Graphics;

/// <summary>
/// Provides high-level 2D drawing operations.
/// All draw calls are batched and submitted to GPU efficiently.
/// </summary>
public unsafe sealed class Renderer : IDisposable
{
    private readonly RenderContext* _context;
    private Span<DrawCommand> _commands;
    private int _commandCount;
    
    internal Renderer(RenderContext* context)
    {
        _context = context;
        _commands = new Span<DrawCommand>(
            (void*)context->command_buffer,
            (int)context->command_capacity
        );
        _commandCount = 0;
    }
    
    // ========================================================================
    // BASIC SHAPES
    // ========================================================================
    
    /// <summary>
    /// Draws a filled rectangle.
    /// </summary>
    public void DrawRectangle(float x, float y, float width, float height, Color color)
    {
        ref var cmd = ref _commands[_commandCount++];
        cmd.command_type = CommandType.Rectangle;
        cmd.data.rectangle = new RectangleData
        {
            x = x,
            y = y,
            width = width,
            height = height,
            color = color.ToUInt32()
        };
    }
    
    /// <summary>
    /// Draws a filled rectangle using a Rectangle struct.
    /// </summary>
    public void DrawRectangle(Rectangle rect, Color color)
    {
        DrawRectangle(rect.X, rect.Y, rect.Width, rect.Height, color);
    }
    
    /// <summary>
    /// Draws a line between two points.
    /// </summary>
    public void DrawLine(
        float x1, float y1,
        float x2, float y2,
        Color color,
        float thickness = 1f)
    {
        ref var cmd = ref _commands[_commandCount++];
        cmd.command_type = CommandType.Line;
        cmd.data.line = new LineData
        {
            x1 = x1,
            y1 = y1,
            x2 = x2,
            y2 = y2,
            color = color.ToUInt32(),
            thickness = thickness
        };
    }
    
    /// <summary>
    /// Clears the screen with the specified color.
    /// </summary>
    public void Clear(Color color)
    {
        ref var cmd = ref _commands[_commandCount++];
        cmd.command_type = CommandType.Clear;
        cmd.data.clear = new ClearData { color = color.ToUInt32() };
    }
    
    // ========================================================================
    // TEXT
    // ========================================================================
    
    /// <summary>
    /// Draws text at the specified position.
    /// </summary>
    public void DrawText(
        string text,
        float x,
        float y,
        float fontSize,
        Color color)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        fixed (byte* ptr = bytes)
        {
            ref var cmd = ref _commands[_commandCount++];
            cmd.command_type = CommandType.Text;
            cmd.data.text = new TextData
            {
                x = x,
                y = y,
                text_ptr = ptr,
                text_len = (nuint)bytes.Length,
                font_size = fontSize,
                color = color.ToUInt32()
            };
        }
    }
    
    // ========================================================================
    // SPRITES
    // ========================================================================
    
    /// <summary>
    /// Draws a sprite (texture) at the specified position.
    /// </summary>
    public void DrawSprite(
        Texture texture,
        float x,
        float y,
        float width,
        float height)
    {
        ref var cmd = ref _commands[_commandCount++];
        cmd.command_type = CommandType.Sprite;
        cmd.data.sprite = new SpriteData
        {
            x = x,
            y = y,
            width = width,
            height = height,
            texture_id = texture.Id,
            source_x = 0,
            source_y = 0,
            source_width = texture.Width,
            source_height = texture.Height
        };
    }
    
    /// <summary>
    /// Draws a sprite with source rectangle (for sprite sheets).
    /// </summary>
    public void DrawSprite(
        Texture texture,
        Rectangle destination,
        Rectangle source)
    {
        ref var cmd = ref _commands[_commandCount++];
        cmd.command_type = CommandType.Sprite;
        cmd.data.sprite = new SpriteData
        {
            x = destination.X,
            y = destination.Y,
            width = destination.Width,
            height = destination.Height,
            texture_id = texture.Id,
            source_x = source.X,
            source_y = source.Y,
            source_width = source.Width,
            source_height = source.Height
        };
    }
    
    // ========================================================================
    // DISPOSAL
    // ========================================================================
    
    public void Dispose()
    {
        // Submit command count to Rust
        _context->command_count = (nuint)_commandCount;
    }
}
```

