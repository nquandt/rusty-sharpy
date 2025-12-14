namespace Engine.Framework.Frames;

/// <summary>
/// Result of event handling in WindowFrame.HandleEvent().
/// Determines whether event propagation should continue.
/// </summary>
public enum EventResult
{
    /// <summary>
    /// Event was consumed by this frame. Stop propagation to other frames.
    /// </summary>
    Consumed,
    
    /// <summary>
    /// Event was not consumed. Continue propagation to next frame in z-order.
    /// </summary>
    PassThrough
}

