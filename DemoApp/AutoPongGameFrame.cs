using Engine.Framework;
using Engine.Framework.Frames;
using Engine.Framework.Math;
using System;

namespace DemoApp;

/// <summary>
/// WindowFrame for the automated Pong game.
/// Paddles follow the ball automatically - no input needed.
/// </summary>
class AutoPongGameFrame : WindowFrame
{
    private const float PADDLE_WIDTH = 20.0f;
    private const float PADDLE_HEIGHT = 100.0f;
    private const float BALL_SIZE = 15.0f;
    private const float PADDLE_SPEED = 400.0f;
    private const float BALL_SPEED = 350.0f;
    private const float PADDLE_MARGIN = 30.0f;
    
    // Game state
    private Vector2 _leftPaddlePos;
    private Vector2 _rightPaddlePos;
    private Vector2 _ballPos;
    private Vector2 _ballVelocity;
    private int _leftScore;
    private int _rightScore;
    
    public AutoPongGameFrame() : base("auto-pong-game")
    {
        // Set bounds to full window
        GetBounds = WindowFrameBounds.FullWindow();
    }
    
    protected override void OnAttach()
    {
        base.OnAttach();
        ResetGame();
    }
    
    private void ResetGame()
    {
        if (Window == null) return;
        
        var windowWidth = Window.Width;
        var windowHeight = Window.Height;
        
        // Reset paddles to center vertically
        _leftPaddlePos = new Vector2(PADDLE_MARGIN, windowHeight / 2 - PADDLE_HEIGHT / 2);
        _rightPaddlePos = new Vector2(windowWidth - PADDLE_MARGIN - PADDLE_WIDTH, windowHeight / 2 - PADDLE_HEIGHT / 2);
        
        // Reset ball to center
        _ballPos = new Vector2(windowWidth / 2 - BALL_SIZE / 2, windowHeight / 2 - BALL_SIZE / 2);
        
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
        if (Window == null) return;
        
        var windowWidth = Window.Width;
        var windowHeight = Window.Height;
        
        // Update ball position
        _ballPos += _ballVelocity * deltaTime;
        
        // Ball collision with top/bottom walls
        if (_ballPos.Y <= 0 || _ballPos.Y >= windowHeight - BALL_SIZE)
        {
            _ballVelocity.Y = -_ballVelocity.Y;
            _ballPos.Y = Math.Clamp(_ballPos.Y, 0, windowHeight - BALL_SIZE);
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
        _leftPaddlePos.Y = Math.Clamp(_leftPaddlePos.Y, 0, windowHeight - PADDLE_HEIGHT);
        _rightPaddlePos.Y = Math.Clamp(_rightPaddlePos.Y, 0, windowHeight - PADDLE_HEIGHT);
        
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
        if (_ballPos.X + BALL_SIZE >= windowWidth - PADDLE_MARGIN - PADDLE_WIDTH &&
            _ballPos.X + BALL_SIZE <= windowWidth - PADDLE_MARGIN &&
            _ballPos.Y + BALL_SIZE >= _rightPaddlePos.Y &&
            _ballPos.Y <= _rightPaddlePos.Y + PADDLE_HEIGHT &&
            _ballVelocity.X > 0)
        {
            _ballVelocity.X = -_ballVelocity.X;
            // Add some spin based on where ball hits paddle
            var hitPos = (_ballPos.Y + BALL_SIZE / 2) - (_rightPaddlePos.Y + PADDLE_HEIGHT / 2);
            var normalizedHit = hitPos / (PADDLE_HEIGHT / 2);
            _ballVelocity.Y += normalizedHit * 100.0f;
            _ballPos.X = windowWidth - PADDLE_MARGIN - PADDLE_WIDTH - BALL_SIZE;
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
        else if (_ballPos.X > windowWidth)
        {
            _leftScore++;
            ResetBall();
        }
    }
    
    private void ResetBall()
    {
        if (Window == null) return;
        
        var windowWidth = Window.Width;
        var windowHeight = Window.Height;
        
        _ballPos = new Vector2(windowWidth / 2 - BALL_SIZE / 2, windowHeight / 2 - BALL_SIZE / 2);
        
        var random = new Random();
        var angle = (float)(random.NextDouble() * Math.PI / 3 - Math.PI / 6);
        if (random.Next(2) == 0) angle += (float)Math.PI;
        
        _ballVelocity = new Vector2(
            MathF.Cos(angle) * BALL_SPEED,
            MathF.Sin(angle) * BALL_SPEED
        );
    }
    
    protected override void OnRender(Renderer renderer)
    {
        if (Window == null) return;
        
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
        
        // Draw FPS (need to get this from somewhere - TODO: add to WindowFrame or pass via renderer)
        // renderer.DrawText(10, 10, 18, $"FPS: {FPS:F1}", Color.LightGray);
    }
}

