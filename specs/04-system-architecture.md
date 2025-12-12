# 4. System Architecture

## 4.1 Data Flow

```
Frame Start
     ↓
[C#] GameApplication.Run() starts loop
     ↓
[C#] Window.PollEvents()
     ↓
[Rust] window_poll_events() → returns input events
     ↓
[C#] Process input, distribute to listeners
     ↓
[C#] GameApplication.Update(deltaTime)
     ↓
[C#] Scene.OnUpdate(deltaTime) - game logic
     ↓
[C#] Window.Render()
     ↓
[Rust] window_begin_frame() → returns RenderContext pointer
     ↓
[C#] Renderer writes commands to shared buffer (ZERO COPY)
     ↓
[C#] Scene.OnRender(renderer)
     |  → renderer.DrawRectangle(...)  [writes to buffer]
     |  → renderer.DrawText(...)       [writes to buffer]
     |  → renderer.DrawSprite(...)     [writes to buffer]
     ↓
[C#] Renderer.Dispose() sets command_count
     ↓
[Rust] window_end_frame()
     |  → Batch commands by type
     |  → Submit to GPU
     |  → Present frame
     ↓
Frame End (repeat)
```

## 4.2 Memory Model

```
┌─────────────────────────────────────────────────┐
│              C# Managed Heap                    │
│                                                 │
│  ┌──────────────────────────────────────────┐  │
│  │  High-level objects (Scene, GameObjects) │  │
│  └──────────────────────────────────────────┘  │
│                                                 │
│  ┌──────────────────────────────────────────┐  │
│  │  Span<DrawCommand> _commands             │  │
│  │  (Points to Rust memory via pointer)     │  │
│  └──────────────────────────────────────────┘  │
└─────────────────────────────────────────────────┘
                     ↓ (pointer)
┌─────────────────────────────────────────────────┐
│              Rust Heap                          │
│                                                 │
│  ┌──────────────────────────────────────────┐  │
│  │  Command Buffer                          │  │
│  │  [DrawCommand; CAPACITY]                 │  │
│  │  (Shared with C# - zero copy)            │  │
│  └──────────────────────────────────────────┘  │
│                                                 │
│  ┌──────────────────────────────────────────┐  │
│  │  GPU Resources (Textures, Buffers)       │  │
│  └──────────────────────────────────────────┘  │
└─────────────────────────────────────────────────┘
                     ↓
                   [GPU]
```

