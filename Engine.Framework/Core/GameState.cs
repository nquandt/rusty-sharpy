namespace Engine.Framework.Core;

/// <summary>
/// Base class for game state.
/// Contains only frame-level state common to all games (DeltaTime, FrameNumber, etc.).
/// Games should inherit from this to add their own game-specific state.
/// </summary>
public class GameState
{
    /// <summary>
    /// Gets or sets the time since the last frame (in seconds).
    /// </summary>
    public float DeltaTime { get; set; }
    
    /// <summary>
    /// Gets or sets the total time since the application started (in seconds).
    /// </summary>
    public float TotalTime { get; set; }
    
    /// <summary>
    /// Gets or sets the current frame number (increments each frame).
    /// </summary>
    public ulong FrameNumber { get; set; }
    
    /// <summary>
    /// Resets the base game state to initial values.
    /// Override in derived classes to reset game-specific state.
    /// </summary>
    public virtual void Reset()
    {
        DeltaTime = 0f;
        TotalTime = 0f;
        FrameNumber = 0;
    }
}

