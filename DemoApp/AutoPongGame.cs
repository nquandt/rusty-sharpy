using Engine.Framework;
using Engine.Framework.Math;
using System;

namespace DemoApp;

/// <summary>
/// Automated Pong game - no inputs needed, paddles follow the ball automatically.
/// Used to test rendering without worrying about input system.
/// </summary>
class AutoPongGame : GameApplication
{
    private const float PADDLE_WIDTH = 20.0f;
    private const float PADDLE_HEIGHT = 100.0f;
    private const float BALL_SIZE = 15.0f;
    private const float PADDLE_SPEED = 400.0f;
    private const float BALL_SPEED = 350.0f;
    private const float PADDLE_MARGIN = 30.0f;
    private const float WINDOW_WIDTH = 1200.0f;
    private const float WINDOW_HEIGHT = 800.0f;
    
    private readonly Window _window;
    
    // Game state
    private Vector2 _leftPaddlePos;
    private Vector2 _rightPaddlePos;
    private Vector2 _ballPos;
    private Vector2 _ballVelocity;
    private int _leftScore;
    private int _rightScore;
    
    /// <summary>
    /// Initializes a new automated Pong game with the specified window.
    /// Window should be created in Program.cs.
    /// </summary>
    public AutoPongGame(Window window) : base(window)
    {
        _window = window ?? throw new ArgumentNullException(nameof(window));
    }
    
    protected override void OnInitialize(InputEventSubscriptionHelper events)
    {
        Console.WriteLine("Initializing Automated Pong game...");
        Console.WriteLine("Paddles will move automatically to follow the ball.");
        
        // Note: This game doesn't use input, so we ignore the events parameter
        ResetGame();
    }
    
    private void ResetGame()
    {
        // Reset paddles to center vertically
        _leftPaddlePos = new Vector2(PADDLE_MARGIN, WINDOW_HEIGHT / 2 - PADDLE_HEIGHT / 2);
        _rightPaddlePos = new Vector2(WINDOW_WIDTH - PADDLE_MARGIN - PADDLE_WIDTH, WINDOW_HEIGHT / 2 - PADDLE_HEIGHT / 2);
        
        // Reset ball to center
        _ballPos = new Vector2(WINDOW_WIDTH / 2 - BALL_SIZE / 2, WINDOW_HEIGHT / 2 - BALL_SIZE / 2);
        
        // Random initial direction
        var random = new Random();
        var angle = (float)(random.NextDouble() * Math.PI / 3 - Math.PI / 6); // -30 to +30 degrees
        if (random.Next(2) == 0) angle += (float)Math.PI; // Random left/right
        
        _ballVelocity = new Vector2(
            MathF.Cos(angle) * BALL_SPEED,
            MathF.Sin(angle) * BALL_SPEED
        );
    }
    
    protected override void OnUpdate(float deltaTime)
    {
        // Update ball position
        _ballPos += _ballVelocity * deltaTime;
        
        // Ball collision with top/bottom walls
        if (_ballPos.Y <= 0 || _ballPos.Y >= WINDOW_HEIGHT - BALL_SIZE)
        {
            _ballVelocity.Y = -_ballVelocity.Y;
            _ballPos.Y = Math.Clamp(_ballPos.Y, 0, WINDOW_HEIGHT - BALL_SIZE);
        }
        
        // Automated paddle movement - follow the ball
        var leftTargetY = _ballPos.Y + BALL_SIZE / 2 - PADDLE_HEIGHT / 2;
        var rightTargetY = _ballPos.Y + BALL_SIZE / 2 - PADDLE_HEIGHT / 2;
        
        // Move left paddle towards target
        if (_leftPaddlePos.Y < leftTargetY)
        {
            _leftPaddlePos.Y += PADDLE_SPEED * deltaTime;
            if (_leftPaddlePos.Y > leftTargetY) _leftPaddlePos.Y = leftTargetY;
        }
        else if (_leftPaddlePos.Y > leftTargetY)
        {
            _leftPaddlePos.Y -= PADDLE_SPEED * deltaTime;
            if (_leftPaddlePos.Y < leftTargetY) _leftPaddlePos.Y = leftTargetY;
        }
        
        // Move right paddle towards target
        if (_rightPaddlePos.Y < rightTargetY)
        {
            _rightPaddlePos.Y += PADDLE_SPEED * deltaTime;
            if (_rightPaddlePos.Y > rightTargetY) _rightPaddlePos.Y = rightTargetY;
        }
        else if (_rightPaddlePos.Y > rightTargetY)
        {
            _rightPaddlePos.Y -= PADDLE_SPEED * deltaTime;
            if (_rightPaddlePos.Y < rightTargetY) _rightPaddlePos.Y = rightTargetY;
        }
        
        // Clamp paddles to screen
        _leftPaddlePos.Y = Math.Clamp(_leftPaddlePos.Y, 0, WINDOW_HEIGHT - PADDLE_HEIGHT);
        _rightPaddlePos.Y = Math.Clamp(_rightPaddlePos.Y, 0, WINDOW_HEIGHT - PADDLE_HEIGHT);
        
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
        }
        
        // Ball collision with right paddle
        if (_ballPos.X + BALL_SIZE >= WINDOW_WIDTH - PADDLE_MARGIN - PADDLE_WIDTH &&
            _ballPos.X + BALL_SIZE <= WINDOW_WIDTH - PADDLE_MARGIN &&
            _ballPos.Y + BALL_SIZE >= _rightPaddlePos.Y &&
            _ballPos.Y <= _rightPaddlePos.Y + PADDLE_HEIGHT &&
            _ballVelocity.X > 0)
        {
            _ballVelocity.X = -_ballVelocity.X;
            // Add some spin based on where ball hits paddle
            var hitPos = (_ballPos.Y + BALL_SIZE / 2) - (_rightPaddlePos.Y + PADDLE_HEIGHT / 2);
            var normalizedHit = hitPos / (PADDLE_HEIGHT / 2);
            _ballVelocity.Y += normalizedHit * 100.0f;
            _ballPos.X = WINDOW_WIDTH - PADDLE_MARGIN - PADDLE_WIDTH - BALL_SIZE;
        }
        
        // Clamp ball velocity
        var maxSpeed = BALL_SPEED * 1.5f;
        if (_ballVelocity.Length > maxSpeed)
        {
            _ballVelocity = _ballVelocity.Normalized() * maxSpeed;
        }
        
        // Score points
        if (_ballPos.X < 0)
        {
            _rightScore++;
            ResetBall();
        }
        else if (_ballPos.X > WINDOW_WIDTH)
        {
            _leftScore++;
            ResetBall();
        }
    }
    
    private void ResetBall()
    {
        _ballPos = new Vector2(WINDOW_WIDTH / 2 - BALL_SIZE / 2, WINDOW_HEIGHT / 2 - BALL_SIZE / 2);
        
        var random = new Random();
        var angle = (float)(random.NextDouble() * Math.PI / 3 - Math.PI / 6);
        if (random.Next(2) == 0) angle += (float)Math.PI;
        
        _ballVelocity = new Vector2(
            MathF.Cos(angle) * BALL_SPEED,
            MathF.Sin(angle) * BALL_SPEED
        );
    }
    
    protected override void OnRender(Window window, Renderer renderer)
    {
        // Clear with dark background
        renderer.Clear(new Color(10, 10, 20));
        
        // MINIMAL TEST: Draw just 3 large, obvious rectangles
        // If these don't show up, rendering is broken
        renderer.DrawRectangle(100, 100, 300, 300, Color.Red);      // Large red square
        renderer.DrawRectangle(500, 300, 200, 200, Color.Blue);    // Large blue square  
        renderer.DrawRectangle(800, 100, 300, 300, Color.Green);    // Large green square
        
        // Draw paddles
        renderer.DrawRectangle(_leftPaddlePos.X, _leftPaddlePos.Y, PADDLE_WIDTH, PADDLE_HEIGHT, Color.White);
        renderer.DrawRectangle(_rightPaddlePos.X, _rightPaddlePos.Y, PADDLE_WIDTH, PADDLE_HEIGHT, Color.White);
        
        // Draw ball
        renderer.DrawRectangle(_ballPos.X, _ballPos.Y, BALL_SIZE, BALL_SIZE, Color.White);
        
        // Draw FPS
        renderer.DrawText(10, 10, 18, $"FPS: {FPS:F1}", Color.LightGray);
    }
    
    protected override void OnShutdown()
    {
        Console.WriteLine("Shutting down Auto Pong game...");
    }
}

