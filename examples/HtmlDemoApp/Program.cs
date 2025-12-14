using System.IO;
using Engine.Framework;
using Engine.Framework.Frames;
using Engine.Framework.Html;

namespace HtmlDemoApp;

/// <summary>
/// HTML rendering demo application.
/// </summary>
class Program
{
    static void Main(string[] args)
    {
        var app = GameApplication.Create();
        
        // Switch between test modes
        bool useSimpleTest = args.Length > 0 && args[0] == "--simple";
        bool useDebugTest = args.Length > 0 && args[0] == "--debug";
        
        if (useDebugTest)
        {
            app.AddWindow("HTML Debug Test", 1200, 800, resizable: true, vsync: true)
                .AddFrame<DebugHtmlTest>(WindowDefaultBounds.FullWindow)
                .Run();
        }
        else if (useSimpleTest)
        {
            app.AddWindow("HTML Simple Test", 1200, 800, resizable: true, vsync: true)
                .AddFrame<SimpleHtmlTest>(WindowDefaultBounds.FullWindow)
                .Run();
        }
        else
        {
            app.AddWindow("HTML Demo", 1200, 800, resizable: true, vsync: true)
                .AddFrame<HtmlDemoFrame>(WindowDefaultBounds.FullWindow)
                .Run();
        }
    }
}

/// <summary>
/// Demo frame that displays HTML content.
/// </summary>
class HtmlDemoFrame : HtmlFrame
{
    public HtmlDemoFrame() : base()
    {
        Id = "html-demo";
        
        // Load HTML content from file
        var htmlPath = Path.Combine(AppContext.BaseDirectory, "all-snapshots-demo.html");
        if (!File.Exists(htmlPath))
        {
            // Try relative to current directory
            htmlPath = Path.Combine(Directory.GetCurrentDirectory(), "all-snapshots-demo.html");
        }
        
        if (File.Exists(htmlPath))
        {
            var html = File.ReadAllText(htmlPath);
            LoadHtml(html);
        }
        else
        {
            // Fallback to embedded HTML if file not found
            var html = @"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {
            font-family: Default;
            padding: 20px;
            background-color: #667eea;
            color: white;
        }
        h1 {
            color: #ffd700;
            text-align: center;
            border-bottom: 3px solid #ffd700;
            padding-bottom: 10px;
        }
        .container {
            background: rgba(255, 255, 255, 0.1);
            padding: 20px;
            border-radius: 10px;
            margin: 20px 0;
            border: 2px solid rgba(255, 255, 255, 0.3);
        }
        .button {
            background: #4CAF50;
            color: white;
            padding: 10px 20px;
            border-radius: 5px;
            display: inline-block;
            margin: 10px 5px;
            cursor: pointer;
        }
        .button:hover {
            background: #45a049;
        }
        code {
            background: rgba(0, 0, 0, 0.3);
            padding: 2px 6px;
            border-radius: 3px;
            font-family: Monospace;
        }
        ul {
            list-style-type: disc;
            margin-left: 20px;
        }
        li {
            margin: 5px 0;
        }
        .highlight {
            background: rgba(255, 255, 0, 0.3);
            padding: 2px 4px;
        }
    </style>
</head>
<body>
    <h1>HTML Rendering Demo</h1>
    
    <div class=""container"">
        <h2>Welcome to Engine.Framework.Html</h2>
        <p>This is a <strong>complete HTML rendering system</strong> integrated with <code>Engine.Framework</code>.</p>
        <p>It supports:</p>
        <ul>
            <li><strong>HTML Parsing</strong> - Full HTML5 document structure</li>
            <li><strong>CSS Styling</strong> - Complete CSS3 support including:</li>
            <ul>
                <li>Colors, backgrounds, gradients</li>
                <li>Typography (fonts, sizes, weights)</li>
                <li>Box model (margins, padding, borders)</li>
                <li>Layout (block, inline, flex-like)</li>
                <li>Selectors (classes, IDs, pseudo-classes)</li>
            </ul>
            <li><strong>Text Rendering</strong> - With word wrapping and alignment</li>
            <li><strong>Scrolling</strong> - Smooth mouse wheel scrolling</li>
            <li><strong>Responsive Layout</strong> - Automatic layout calculation</li>
        </ul>
    </div>
    
    <div class=""container"">
        <h2>Features</h2>
        <p>This HTML renderer provides <span class=""highlight"">standard web UI features</span>:</p>
        <ul>
            <li>Block and inline layout</li>
            <li>CSS cascading and inheritance</li>
            <li>Text decoration (underline, overline, line-through)</li>
            <li>Borders (solid, dashed, dotted)</li>
            <li>Background colors and gradients</li>
            <li>Box shadows</li>
            <li>Rounded corners (border-radius)</li>
            <li>Opacity and visibility</li>
            <li>Positioning (static, relative, absolute)</li>
        </ul>
    </div>
    
    <div class=""container"">
        <h2>Example Elements</h2>
        <p>Here are some <em>styled elements</em>:</p>
        <div style=""background: rgba(255, 0, 0, 0.2); padding: 15px; margin: 10px 0; border-left: 4px solid red;"">
            <strong>Alert Box:</strong> This is a styled div with a red border.
        </div>
        <div style=""background: rgba(0, 255, 0, 0.2); padding: 15px; margin: 10px 0; border-left: 4px solid green;"">
            <strong>Success Box:</strong> This is a styled div with a green border.
        </div>
        <p>You can scroll this page with the <strong>mouse wheel</strong>!</p>
    </div>
    
    <div class=""container"">
        <h2>Typography Examples</h2>
        <p style=""font-size: 18px;"">Large text (18px)</p>
        <p style=""font-size: 12px;"">Small text (12px)</p>
        <p style=""font-weight: bold;"">Bold text</p>
        <p style=""font-style: italic;"">Italic text</p>
        <p style=""text-decoration: underline;"">Underlined text</p>
        <p style=""text-decoration: line-through;"">Strikethrough text</p>
    </div>
    
    <div class=""container"">
        <h2>More Content</h2>
        <p>This page demonstrates the full capabilities of the HTML rendering system.</p>
        <p>Keep scrolling to see more content...</p>
        <p>Lorem ipsum dolor sit amet, consectetur adipiscing elit. Sed do eiusmod tempor incididunt ut labore et dolore magna aliqua.</p>
        <p>Ut enim ad minim veniam, quis nostrud exercitation ullamco laboris nisi ut aliquip ex ea commodo consequat.</p>
        <p>Duis aute irure dolor in reprehenderit in voluptate velit esse cillum dolore eu fugiat nulla pariatur.</p>
        <p>Excepteur sint occaecat cupidatat non proident, sunt in culpa qui officia deserunt mollit anim id est laborum.</p>
    </div>
    
    <div class=""container"">
        <h2>Even More Content</h2>
        <p>This section is here to demonstrate scrolling functionality.</p>
        <p>Scroll down to see more content below.</p>
        <p>Each paragraph adds to the total height of the document.</p>
        <p>When the content exceeds the viewport height, scrolling becomes available.</p>
    </div>
    
    <div class=""container"">
        <h2>Final Section</h2>
        <p>This is the last section of the demo page.</p>
        <p>Thank you for trying out <strong>Engine.Framework.Html</strong>!</p>
        <p style=""text-align: center; font-size: 14px; color: rgba(255, 255, 255, 0.8);"">
            Built with Engine.Framework - A modern 2D graphics engine
        </p>
    </div>
</body>
</html>";
            LoadHtml(html);
        }
    }
}
