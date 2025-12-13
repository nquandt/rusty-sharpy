using Engine.Framework;
using Engine.Framework.Frames;
using Engine.Framework.Input;
using Engine.Framework.Math;
using Engine.Framework.Core;
using System;

namespace DemoApp;

/// <summary>
/// WindowFrame for the Pong game.
/// Contains all game logic and rendering.
/// </summary>
class PongGameFrame : WindowFrame
{
    private const float PADDLE_WIDTH = 20.0f;
    private const float PADDLE_HEIGHT = 100.0f;
    private const float BALL_SIZE = 15.0f;
    private const float PADDLE_SPEED = 400.0f;
    private const float BALL_SPEED = 350.0f;
    private const float PADDLE_MARGIN = 30.0f;
    
    // Game-specific state (extends base GameState)
    private class PongGameState : GameState
    {
        public bool IsPaused { get; set; }
        public bool IsStarted { get; set; }
        public float GameTime { get; set; }
        public float Countdown { get; set; }
        
        public override void Reset()
        {
            base.Reset();
            IsPaused = false;
            IsStarted = false;
            GameTime = 0f;
            Countdown = 1.0f;
        }
    }
    
    private PongGameState _gameState = new();
    
    // Game entities
    private Vector2 _leftPaddlePos;
    private Vector2 _rightPaddlePos;
    private Vector2 _ballPos;
    private Vector2 _ballVelocity;
    private int _leftScore;
    private int _rightScore;
    private int _totalHits; // Track paddle hits for speed increase
    
    public PongGameFrame() : base("pong-game")
    {
        // Set bounds to full window
        GetBounds = WindowFrameBounds.FullWindow();
    }
    
    protected override void OnAttach()
    {
        base.OnAttach();
        
        // Subscribe to input events - frames own their subscriptions
        // Subscriptions are automatically disposed when frame is detached
        
        // Discrete events (fire once)
        InputEvents.Subscribe(InputEventNames.OnKeyPressed, Key.Space, TogglePause);
        InputEvents.Subscribe(InputEventNames.OnKeyPressed, Key.Escape, ResetGame);
        
        // Continuous movement events (fire every frame with deltaTime)
        InputEvents.Subscribe(InputEventNames.OnKeyDown, Key.W, (dt) => MoveLeftPaddleUp(dt));
        InputEvents.Subscribe(InputEventNames.OnKeyDown, Key.S, (dt) => MoveLeftPaddleDown(dt));
        InputEvents.Subscribe(InputEventNames.OnKeyDown, Key.Up, (dt) => MoveRightPaddleUp(dt));
        InputEvents.Subscribe(InputEventNames.OnKeyDown, Key.Down, (dt) => MoveRightPaddleDown(dt));
        
        ResetGame();
    }
    
    public void ResetGame()
    {
        // Use frame bounds, not window dimensions - frame might not fill entire window
        var frameWidth = Bounds.Width;
        var frameHeight = Bounds.Height;
        
        // Reset paddles - LEFT paddle on LEFT side, RIGHT paddle on RIGHT side
        _leftPaddlePos = new Vector2(PADDLE_MARGIN, frameHeight / 2 - PADDLE_HEIGHT / 2);
        _rightPaddlePos = new Vector2(frameWidth - PADDLE_MARGIN - PADDLE_WIDTH, frameHeight / 2 - PADDLE_HEIGHT / 2);
        
        // Reset ball to center
        _ballPos = new Vector2(frameWidth / 2 - BALL_SIZE / 2, frameHeight / 2 - BALL_SIZE / 2);
        
        // Random initial direction
        var random = new Random();
        var angle = (float)(random.NextDouble() * Math.PI / 3 - Math.PI / 6); // -30 to +30 degrees
        if (random.Next(2) == 0) angle += (float)Math.PI; // Random left/right
        
        _ballVelocity = new Vector2(
            MathF.Cos(angle) * BALL_SPEED,
            MathF.Sin(angle) * BALL_SPEED
        );
        
        _gameState.Reset();
        _totalHits = 0;
    }
    
    // Public methods for input subscriptions to call
    public void TogglePause()
    {
        if (!_gameState.IsStarted)
        {
            _gameState.IsStarted = true;
            _gameState.Countdown = 0;
        }
        else
        {
            _gameState.IsPaused = !_gameState.IsPaused;
        }
    }
    
    public void MoveLeftPaddleUp(float deltaTime)
    {
        if (!_gameState.IsPaused)
            _leftPaddlePos.Y -= PADDLE_SPEED * deltaTime;
    }
    
    public void MoveLeftPaddleDown(float deltaTime)
    {
        if (!_gameState.IsPaused)
            _leftPaddlePos.Y += PADDLE_SPEED * deltaTime;
    }
    
    public void MoveRightPaddleUp(float deltaTime)
    {
        if (!_gameState.IsPaused)
            _rightPaddlePos.Y -= PADDLE_SPEED * deltaTime;
    }
    
    public void MoveRightPaddleDown(float deltaTime)
    {
        if (!_gameState.IsPaused)
            _rightPaddlePos.Y += PADDLE_SPEED * deltaTime;
    }
    
    protected override void OnUpdate(float deltaTime)
    {
        // Window is guaranteed to be non-null here (guarded in WindowFrame.Update)
        
        // Update countdown - auto-start after countdown
        if (!_gameState.IsStarted && _gameState.Countdown > 0)
        {
            _gameState.Countdown -= deltaTime;
            if (_gameState.Countdown <= 0)
            {
                _gameState.IsStarted = true;
                _gameState.Countdown = 0;
            }
        }
        
        // Decrement countdown after game starts to fade out "PLAYING" text
        if (_gameState.IsStarted && !_gameState.IsPaused && _gameState.Countdown > -1.0f)
        {
            _gameState.Countdown -= deltaTime;
        }
        
        // Update game time (only when playing)
        if (_gameState.IsStarted && !_gameState.IsPaused)
        {
            _gameState.GameTime += deltaTime;
        }
        
        // Clamp paddles to frame bounds (movement is handled by subscriptions with deltaTime)
        // Use frame bounds, not window dimensions - coordinates are frame-local
        var frameHeight = Bounds.Height;
        _leftPaddlePos.Y = Math.Clamp(_leftPaddlePos.Y, 0, frameHeight - PADDLE_HEIGHT);
        _rightPaddlePos.Y = Math.Clamp(_rightPaddlePos.Y, 0, frameHeight - PADDLE_HEIGHT);
        
        // Update ball if game is started and not paused
        if (_gameState.IsStarted && !_gameState.IsPaused && _gameState.Countdown <= 0)
        {
            // Use frame bounds, not window dimensions - coordinates are frame-local
            var frameWidth = Bounds.Width;
            var frameHeight2 = Bounds.Height;
            
            // Gradually increase ball speed over time (every 5 seconds, increase by 5%)
            var speedMultiplier = 1.0f + (_gameState.GameTime / 5.0f) * 0.05f;
            var currentSpeed = _ballVelocity.Length;
            var baseSpeed = BALL_SPEED * speedMultiplier;
            
            // Ensure ball maintains direction but increases speed
            if (currentSpeed < baseSpeed)
            {
                _ballVelocity = _ballVelocity.Normalized() * baseSpeed;
            }
            
            _ballPos += _ballVelocity * deltaTime;
            
            // Ball collision with top/bottom walls (frame bounds)
            if (_ballPos.Y <= 0 || _ballPos.Y >= frameHeight2 - BALL_SIZE)
            {
                _ballVelocity.Y = -_ballVelocity.Y;
                _ballPos.Y = Math.Clamp(_ballPos.Y, 0, frameHeight2 - BALL_SIZE);
            }
            
            // Ball collision with left paddle
            if (_ballPos.X <= PADDLE_MARGIN + PADDLE_WIDTH &&
                _ballPos.X >= PADDLE_MARGIN &&
                _ballPos.Y + BALL_SIZE >= _leftPaddlePos.Y &&
                _ballPos.Y <= _leftPaddlePos.Y + PADDLE_HEIGHT &&
                _ballVelocity.X < 0)
            {
                _ballVelocity.X = -_ballVelocity.X;
                // Add some spin based on where ball hits paddle
                var hitPos = (_ballPos.Y + BALL_SIZE / 2) - (_leftPaddlePos.Y + PADDLE_HEIGHT / 2);
                var normalizedHit = hitPos / (PADDLE_HEIGHT / 2);
                _ballVelocity.Y += normalizedHit * 100.0f;
                _ballPos.X = PADDLE_MARGIN + PADDLE_WIDTH;
                
                // Increase speed slightly on each paddle hit (2% per hit)
                _totalHits++;
                var hitSpeedMultiplier = 1.0f + (_totalHits * 0.02f);
                var newSpeed = _ballVelocity.Length * hitSpeedMultiplier;
                _ballVelocity = _ballVelocity.Normalized() * newSpeed;
            }
            
            // Ball collision with right paddle
            if (_ballPos.X + BALL_SIZE >= frameWidth - PADDLE_MARGIN - PADDLE_WIDTH &&
                _ballPos.X + BALL_SIZE <= frameWidth - PADDLE_MARGIN &&
                _ballPos.Y + BALL_SIZE >= _rightPaddlePos.Y &&
                _ballPos.Y <= _rightPaddlePos.Y + PADDLE_HEIGHT &&
                _ballVelocity.X > 0)
            {
                _ballVelocity.X = -_ballVelocity.X;
                // Add some spin based on where ball hits paddle
                var hitPos = (_ballPos.Y + BALL_SIZE / 2) - (_rightPaddlePos.Y + PADDLE_HEIGHT / 2);
                var normalizedHit = hitPos / (PADDLE_HEIGHT / 2);
                _ballVelocity.Y += normalizedHit * 100.0f;
                _ballPos.X = frameWidth - PADDLE_MARGIN - PADDLE_WIDTH - BALL_SIZE;
                
                // Increase speed slightly on each paddle hit (2% per hit)
                _totalHits++;
                var hitSpeedMultiplier = 1.0f + (_totalHits * 0.02f);
                var newSpeed = _ballVelocity.Length * hitSpeedMultiplier;
                _ballVelocity = _ballVelocity.Normalized() * newSpeed;
            }
            
            // Clamp ball velocity (max 3x base speed to prevent it from getting too fast)
            var maxSpeed = BALL_SPEED * 3.0f;
            if (_ballVelocity.Length > maxSpeed)
            {
                _ballVelocity = _ballVelocity.Normalized() * maxSpeed;
            }
            
            // Score points (ball left/right of frame bounds)
            if (_ballPos.X < 0)
            {
                _rightScore++;
                ResetBall();
            }
            else if (_ballPos.X > frameWidth)
            {
                _leftScore++;
                ResetBall();
            }
        }
    }
    
    private void ResetBall()
    {
        // Use frame bounds, not window dimensions - coordinates are frame-local
        var frameWidth = Bounds.Width;
        var frameHeight = Bounds.Height;
        
        _ballPos = new Vector2(frameWidth / 2 - BALL_SIZE / 2, frameHeight / 2 - BALL_SIZE / 2);
        
        var random = new Random();
        var angle = (float)(random.NextDouble() * Math.PI / 3 - Math.PI / 6);
        if (random.Next(2) == 0) angle += (float)Math.PI;
        
        // Reset ball to base speed, but keep game time multiplier
        var speedMultiplier = 1.0f + (_gameState.GameTime / 5.0f) * 0.05f;
        var baseSpeed = BALL_SPEED * speedMultiplier;
        
        _ballVelocity = new Vector2(
            MathF.Cos(angle) * baseSpeed,
            MathF.Sin(angle) * baseSpeed
        );
        
        _gameState.Countdown = 1.0f;
    }
    
    protected override void OnRender(Renderer renderer)
    {
        // Use frame bounds, not window dimensions - coordinates are frame-local
        var frameWidth = Bounds.Width;
        var frameHeight = Bounds.Height;
        
        // Clear with dark background - use byte values (0-255)
        renderer.Clear(new Color(10, 10, 20, 255));
        
        // Draw center line
        for (int i = 0; i < 40; i++)
        {
            var y = i * 20.0f + 10.0f;
            renderer.DrawRectangle(frameWidth / 2 - 2, y, 4, 10, new Color(100, 100, 100));
        }
        
        // Draw paddles
        renderer.DrawRectangle(_leftPaddlePos.X, _leftPaddlePos.Y, PADDLE_WIDTH, PADDLE_HEIGHT, Color.White);
        renderer.DrawRectangle(_rightPaddlePos.X, _rightPaddlePos.Y, PADDLE_WIDTH, PADDLE_HEIGHT, Color.White);
        
        // Draw ball
        renderer.DrawRectangle(_ballPos.X, _ballPos.Y, BALL_SIZE, BALL_SIZE, Color.Yellow);
        
        // Debug: Draw large rectangle at ball position
        renderer.DrawRectangle(_ballPos.X - 20, _ballPos.Y - 20, BALL_SIZE + 40, BALL_SIZE + 40, Color.Magenta);
        
        // Draw scores
        var scoreY = 50.0f;
        renderer.DrawText(frameWidth / 2 - 150, scoreY, 72, _leftScore.ToString(), Color.White);
        renderer.DrawText(frameWidth / 2 + 100, scoreY, 72, _rightScore.ToString(), Color.White);
        
        // Draw countdown or pause message
        if (!_gameState.IsStarted && _gameState.Countdown > 0)
        {
            var countdownText = MathF.Ceiling(_gameState.Countdown).ToString();
            renderer.DrawText(frameWidth / 2 - 30, frameHeight / 2, 48, countdownText, Color.Yellow);
            renderer.DrawText(frameWidth / 2 - 150, frameHeight / 2 + 50, 24, "Press SPACE to start", Color.Yellow);
        }
        else if (_gameState.IsPaused)
        {
            renderer.DrawText(frameWidth / 2 - 80, frameHeight / 2, 36, "PAUSED", Color.Yellow);
            renderer.DrawText(frameWidth / 2 - 120, frameHeight / 2 + 50, 24, "Press SPACE to resume", Color.Yellow);
        }
        else if (_gameState.IsStarted)
        {
            // Show "PLAYING" briefly after start
            if (_gameState.Countdown > -0.5f)
            {
                renderer.DrawText(frameWidth / 2 - 100, frameHeight / 2, 36, "PLAYING!", Color.Green);
            }
        }
        
        // Draw instructions
        renderer.DrawText(10, 10, 18, "W/S: Left Paddle | Up/Down: Right Paddle", Color.LightGray);
        renderer.DrawText(10, 30, 18, "Space: Start/Pause | ESC: Reset", Color.LightGray);
        renderer.DrawText(10, 50, 16, "Make sure window has focus!", Color.Yellow);
        
        // Draw FPS counter (calculate from deltaTime)
        if (Window != null && Window.Input.DeltaTime > 0.0f)
        {
            var fps = 1.0f / Window.Input.DeltaTime;
            renderer.DrawText(10, frameHeight - 30, 18, $"FPS: {fps:F1}", Color.LightGray);
        }
    }
}

