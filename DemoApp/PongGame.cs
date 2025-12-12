using Engine.Framework;
using Engine.Framework.Input;
using Engine.Framework.Math;
using System;
using System.Diagnostics;

namespace DemoApp;

/// <summary>
/// Classic Pong game implementation.
/// </summary>
class PongGame : GameApplication
{
    private const float PADDLE_WIDTH = 20.0f;
    private const float PADDLE_HEIGHT = 100.0f;
    private const float BALL_SIZE = 15.0f;
    private const float PADDLE_SPEED = 400.0f;
    private const float BALL_SPEED = 350.0f;
    private const float PADDLE_MARGIN = 30.0f;
    
    private Keyboard? _keyboard;
    private Window? _window;
    
    // Game state
    private Vector2 _leftPaddlePos;
    private Vector2 _rightPaddlePos;
    private Vector2 _ballPos;
    private Vector2 _ballVelocity;
    private int _leftScore;
    private int _rightScore;
    private bool _gameStarted;
    private bool _gamePaused;
    private float _countdown;
    
    protected override void OnInitialize()
    {
        Console.WriteLine("Initializing Pong game...");
        Console.WriteLine("NOTE: Make sure the game window has focus for keyboard input to work!");
        Console.WriteLine("Click on the window if keyboard input doesn't respond.");
        
        _window = CreateWindow("Rusty Sharpy - Pong", 1200, 800, resizable: false, vsync: true);
        Console.WriteLine($"Window created with ID: {_window.Id}");
        
        _keyboard = new Keyboard(_window);
        
        ResetGame();
    }
    
    private void ResetGame()
    {
        var windowWidth = 1200.0f;
        var windowHeight = 800.0f;
        
        // Reset paddles - LEFT paddle on LEFT side, RIGHT paddle on RIGHT side
        // Left paddle: X = 30 (PADDLE_MARGIN), Y = vertically centered
        _leftPaddlePos = new Vector2(PADDLE_MARGIN, windowHeight / 2 - PADDLE_HEIGHT / 2);
        // Right paddle: X = 1200 - 30 - 20 = 1150, Y = vertically centered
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
        
        _gameStarted = false;
        _gamePaused = false;
        _countdown = 1.0f; // Shorter countdown for faster start
    }
    
    protected override void OnUpdate(float deltaTime)
    {
        try
        {
            // Update keyboard state
            _keyboard?.Update();
            
            // Update paddle positions based on keyboard
            if (_keyboard?.IsKeyDown(Key.W) == true)
            {
                _leftPaddlePos.Y -= PADDLE_SPEED * deltaTime;
            }
            if (_keyboard?.IsKeyDown(Key.S) == true)
            {
                _leftPaddlePos.Y += PADDLE_SPEED * deltaTime;
            }
            if (_keyboard?.IsKeyDown(Key.Up) == true)
            {
                _rightPaddlePos.Y -= PADDLE_SPEED * deltaTime;
            }
            if (_keyboard?.IsKeyDown(Key.Down) == true)
            {
                _rightPaddlePos.Y += PADDLE_SPEED * deltaTime;
            }
            
            // Clamp paddles to screen
            _leftPaddlePos.Y = Math.Clamp(_leftPaddlePos.Y, 0, 800 - PADDLE_HEIGHT);
            _rightPaddlePos.Y = Math.Clamp(_rightPaddlePos.Y, 0, 800 - PADDLE_HEIGHT);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Update error: {ex}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");
        }
        
        // Handle game start/pause
        if (_keyboard?.IsKeyPressed(Key.Space) == true)
        {
            if (!_gameStarted)
            {
                _gameStarted = true;
                _countdown = 0;
            }
            else
            {
                _gamePaused = !_gamePaused;
            }
        }
        
        if (_keyboard?.IsKeyPressed(Key.Escape) == true)
        {
            ResetGame();
        }
        
        // Update countdown - auto-start after countdown
        if (!_gameStarted && _countdown > 0)
        {
            _countdown -= deltaTime;
            if (_countdown <= 0)
            {
                _gameStarted = true;
                _countdown = 0; // Ensure it's 0
            }
        }
        
        // Update ball if game is started and not paused
        if (_gameStarted && !_gamePaused && _countdown <= 0)
        {
            _ballPos += _ballVelocity * deltaTime;
            
            // Ball collision with top/bottom walls
            if (_ballPos.Y <= 0 || _ballPos.Y >= 800 - BALL_SIZE)
            {
                _ballVelocity.Y = -_ballVelocity.Y;
                _ballPos.Y = Math.Clamp(_ballPos.Y, 0, 800 - BALL_SIZE);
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
            }
            
            // Ball collision with right paddle
            if (_ballPos.X + BALL_SIZE >= 1200 - PADDLE_MARGIN - PADDLE_WIDTH &&
                _ballPos.X + BALL_SIZE <= 1200 - PADDLE_MARGIN &&
                _ballPos.Y + BALL_SIZE >= _rightPaddlePos.Y &&
                _ballPos.Y <= _rightPaddlePos.Y + PADDLE_HEIGHT &&
                _ballVelocity.X > 0)
            {
                _ballVelocity.X = -_ballVelocity.X;
                // Add some spin based on where ball hits paddle
                var hitPos = (_ballPos.Y + BALL_SIZE / 2) - (_rightPaddlePos.Y + PADDLE_HEIGHT / 2);
                var normalizedHit = hitPos / (PADDLE_HEIGHT / 2);
                _ballVelocity.Y += normalizedHit * 100.0f;
                _ballPos.X = 1200 - PADDLE_MARGIN - PADDLE_WIDTH - BALL_SIZE;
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
            else if (_ballPos.X > 1200)
            {
                _leftScore++;
                ResetBall();
            }
        }
        
    }
    
    private void ResetBall()
    {
        _ballPos = new Vector2(1200 / 2 - BALL_SIZE / 2, 800 / 2 - BALL_SIZE / 2);
        
        var random = new Random();
        var angle = (float)(random.NextDouble() * Math.PI / 3 - Math.PI / 6);
        if (random.Next(2) == 0) angle += (float)Math.PI;
        
        _ballVelocity = new Vector2(
            MathF.Cos(angle) * BALL_SPEED,
            MathF.Sin(angle) * BALL_SPEED
        );
        
        _countdown = 1.0f;
    }
    
    protected override void OnRender(Window window, Renderer renderer)
    {
        try
        {
            // Clear with dark background - use byte values (0-255)
            renderer.Clear(new Color(10, 10, 20, 255));
        
        // Debug: Draw a large test rectangle to verify rendering works
        renderer.DrawRectangle(100, 100, 200, 200, Color.Red);
        
        // Draw center line
        for (int i = 0; i < 40; i++)
        {
            var y = i * 20.0f + 10.0f;
            renderer.DrawRectangle(1200 / 2 - 2, y, 4, 10, new Color(100, 100, 100));
        }
        
        // Draw paddles - LEFT paddle should be at X=30, RIGHT at X=1150
        // Make them VERY visible for debugging
        renderer.DrawRectangle(_leftPaddlePos.X, _leftPaddlePos.Y, PADDLE_WIDTH, PADDLE_HEIGHT, Color.White);
        renderer.DrawRectangle(_rightPaddlePos.X, _rightPaddlePos.Y, PADDLE_WIDTH, PADDLE_HEIGHT, Color.White);
        
        // Debug: Draw large colored rectangles at paddle positions
        renderer.DrawRectangle(_leftPaddlePos.X - 10, _leftPaddlePos.Y - 10, PADDLE_WIDTH + 20, PADDLE_HEIGHT + 20, Color.Green);
        renderer.DrawRectangle(_rightPaddlePos.X - 10, _rightPaddlePos.Y - 10, PADDLE_WIDTH + 20, PADDLE_HEIGHT + 20, Color.Blue);
        
        // Draw ball
        renderer.DrawRectangle(_ballPos.X, _ballPos.Y, BALL_SIZE, BALL_SIZE, Color.Yellow);
        
        // Debug: Draw large rectangle at ball position
        renderer.DrawRectangle(_ballPos.X - 20, _ballPos.Y - 20, BALL_SIZE + 40, BALL_SIZE + 40, Color.Magenta);
        
        // Draw scores
        var scoreY = 50.0f;
        renderer.DrawText(1200 / 2 - 150, scoreY, 72, _leftScore.ToString(), Color.White);
        renderer.DrawText(1200 / 2 + 100, scoreY, 72, _rightScore.ToString(), Color.White);
        
        // Draw countdown or pause message
        if (!_gameStarted && _countdown > 0)
        {
            var countdownText = MathF.Ceiling(_countdown).ToString();
            renderer.DrawText(1200 / 2 - 30, 400, 48, countdownText, Color.Yellow);
            renderer.DrawText(1200 / 2 - 150, 450, 24, "Press SPACE to start", Color.Yellow);
        }
        else if (_gamePaused)
        {
            renderer.DrawText(1200 / 2 - 80, 400, 36, "PAUSED", Color.Yellow);
            renderer.DrawText(1200 / 2 - 120, 450, 24, "Press SPACE to resume", Color.Yellow);
        }
        else if (_gameStarted)
        {
            // Show "PLAYING" briefly after start
            if (_countdown > -0.5f)
            {
                renderer.DrawText(1200 / 2 - 100, 400, 36, "PLAYING!", Color.Green);
            }
        }
        
        // Draw instructions
        renderer.DrawText(10, 10, 18, "W/S: Left Paddle | Up/Down: Right Paddle", Color.LightGray);
        renderer.DrawText(10, 30, 18, "Space: Start/Pause | ESC: Reset", Color.LightGray);
        renderer.DrawText(10, 50, 16, "Make sure window has focus!", Color.Yellow);
        
        // Draw FPS
        renderer.DrawText(10, 750, 18, $"FPS: {FPS:F1}", Color.LightGray);
        
        // Debug: Show paddle positions
        renderer.DrawText(10, 100, 16, $"Left: ({_leftPaddlePos.X:F0}, {_leftPaddlePos.Y:F0})", Color.Green);
        renderer.DrawText(10, 120, 16, $"Right: ({_rightPaddlePos.X:F0}, {_rightPaddlePos.Y:F0})", Color.Blue);
        renderer.DrawText(10, 140, 16, $"Ball: ({_ballPos.X:F0}, {_ballPos.Y:F0})", Color.Yellow);
        
        // Debug: Show if any keys are pressed
        if (_keyboard != null)
        {
            var keysPressed = "";
            if (_keyboard.IsKeyDown(Key.W)) keysPressed += "W ";
            if (_keyboard.IsKeyDown(Key.S)) keysPressed += "S ";
            if (_keyboard.IsKeyDown(Key.Up)) keysPressed += "Up ";
            if (_keyboard.IsKeyDown(Key.Down)) keysPressed += "Down ";
            if (_keyboard.IsKeyDown(Key.Space)) keysPressed += "Space ";
            if (!string.IsNullOrEmpty(keysPressed))
            {
                renderer.DrawText(10, 770, 14, $"Keys: {keysPressed}", Color.Green);
            }
        }
        }
        catch (Exception ex)
        {
            // Log error but don't crash - just show error message
            Console.WriteLine($"Render error: {ex}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");
            // Try to render error message
            try
            {
                renderer.Clear(Color.Red);
                renderer.DrawText(10, 10, 24, $"ERROR: {ex.Message}", Color.White);
            }
            catch
            {
                // If even error rendering fails, just ignore
            }
        }
    }
    
    protected override void OnShutdown()
    {
        Console.WriteLine("Shutting down Pong game...");
    }
}

