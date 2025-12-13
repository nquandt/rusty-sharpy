# Fluent API Examples

This document shows examples of using the `GameApplication.Create()` fluent API for various scenarios.

## Basic Usage

### Single Window, Single Frame

```csharp
GameApplication.Create()
    .AddWindow("My Game", 1200, 800)
    .AddFrame(new PongGameFrame(), WindowFrameBounds.FullWindow())
    .Run();
```

## Multiple Frames on One Window

You can add multiple frames to the same window. Frames are rendered in z-order (lower z-order renders first/behind).

### Example: Game + UI Overlay

```csharp
GameApplication.Create()
    .AddWindow("My Game", 1200, 800)
    .AddFrame(new GameFrame(), WindowFrameBounds.FullWindow())
    .AddFrame(new UIFrame(), WindowFrameBounds.FullWindow())  // Overlay on top
    .Run();
```

### Example: Split Screen Layout

```csharp
GameApplication.Create()
    .AddWindow("Split Screen Game", 1600, 900)
    .AddFrame(new Player1Frame(), WindowFrameBounds.Fixed(0, 0, 800, 900))      // Left half
    .AddFrame(new Player2Frame(), WindowFrameBounds.Fixed(800, 0, 800, 900))    // Right half
    .Run();
```

### Example: Game with HUD and Menu Overlay

```csharp
GameApplication.Create()
    .AddWindow("Game with HUD", 1200, 800)
    .AddFrame(new GameFrame(), WindowFrameBounds.FullWindow())                    // Background layer
    .AddFrame(new HUDFrame(), WindowFrameBounds.FullWindow())                    // HUD overlay
    .AddFrame(new MenuOverlayFrame(), WindowFrameBounds.FullWindow())            // Menu on top
    .Run();
```

**Note**: Make sure to set appropriate `ZOrder` values on your frames to control rendering order:
- Lower z-order = renders first (appears behind)
- Higher z-order = renders last (appears on top)

## Multiple Windows

You can create multiple windows. Each window can have its own frames. When you call `AddWindow()`, it becomes the "current window" that subsequent `AddFrame()` calls will target.

### Example: Main Window + Debug Window

```csharp
GameApplication.Create()
    .AddWindow("Main Game", 1200, 800)
    .AddFrame(new GameFrame(), WindowFrameBounds.FullWindow())
    .AddWindow("Debug Panel", 400, 600)  // New window - becomes current
    .AddFrame(new DebugFrame(), WindowFrameBounds.FullWindow())  // Added to Debug window
    .Run();
```

### Example: Editor with Multiple Panels

```csharp
GameApplication.Create()
    .AddWindow("Main Editor", 1600, 900)
    .AddFrame(new EditorViewportFrame(), WindowFrameBounds.Fixed(0, 0, 1200, 900))
    .AddFrame(new PropertiesPanelFrame(), WindowFrameBounds.RightPanel(400))
    .AddWindow("Asset Browser", 800, 600)
    .AddFrame(new AssetBrowserFrame(), WindowFrameBounds.FullWindow())
    .AddWindow("Console", 1200, 200)
    .AddFrame(new ConsoleFrame(), WindowFrameBounds.FullWindow())
    .Run();
```

### Example: Game with Separate Chat Window

```csharp
GameApplication.Create()
    .AddWindow("Game", 1200, 800)
    .AddFrame(new GameFrame(), WindowFrameBounds.FullWindow())
    .AddWindow("Chat", 400, 300)
    .AddFrame(new ChatFrame(), WindowFrameBounds.FullWindow())
    .Run();
```

## Complex Scenarios

### Example: Multi-Window Application with Multiple Frames Each

```csharp
GameApplication.Create()
    // Main game window with game and UI
    .AddWindow("Main Game", 1200, 800)
    .AddFrame(new GameFrame(), WindowFrameBounds.FullWindow())
    .AddFrame(new UIFrame(), WindowFrameBounds.FullWindow())
    
    // Debug window with multiple panels
    .AddWindow("Debug", 800, 600)
    .AddFrame(new StatsPanelFrame(), WindowFrameBounds.TopPanel(200))
    .AddFrame(new LogPanelFrame(), WindowFrameBounds.BottomPanel(400))
    
    // Settings window
    .AddWindow("Settings", 600, 500)
    .AddFrame(new SettingsFrame(), WindowFrameBounds.FullWindow())
    
    .Run();
```

## Using Build() for Customization

If you need to customize the `GameApplication` before running (e.g., override lifecycle methods), use `Build()`:

```csharp
using var app = GameApplication.Create()
    .AddWindow("My Game", 1200, 800)
    .AddFrame(new GameFrame(), WindowFrameBounds.FullWindow())
    .Build();  // Returns GameApplication instead of running

// Customize the application
// app.SomeCustomMethod();

app.Run();
```

## Key Points

1. **Multiple frames on one window**: Just call `AddFrame()` multiple times after `AddWindow()`
2. **Multiple windows**: Call `AddWindow()` multiple times. Each new window becomes the "current window"
3. **Frame order**: Frames are added in the order you call `AddFrame()`, but rendering order is controlled by `ZOrder`
4. **Current window**: The most recently added window is where frames are added until you call `AddWindow()` again

