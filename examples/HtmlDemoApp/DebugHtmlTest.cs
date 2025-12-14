using Engine.Framework;
using Engine.Framework.Frames;
using Engine.Framework.Html;

namespace HtmlDemoApp;

/// <summary>
/// Debug HTML test to see what's being laid out and rendered.
/// </summary>
class DebugHtmlTest : HtmlFrame
{
    public DebugHtmlTest() : base()
    {
        Id = "debug-html-test";
        
        // Very simple test to debug layout - no body background to see what's happening
        var html = @"
<html>
<body style=""padding: 20px;"">
    <h1 style=""color: red; background-color: yellow;"">Heading 1</h1>
    <p style=""color: blue;"">This is a paragraph with blue text.</p>
    <p style=""color: green;"">This is another paragraph with green text.</p>
    <div style=""background-color: cyan; padding: 10px; margin: 10px;"">
        <p>This is inside a cyan div.</p>
    </div>
</body>
</html>";
        
        LoadHtml(html);
    }
}
