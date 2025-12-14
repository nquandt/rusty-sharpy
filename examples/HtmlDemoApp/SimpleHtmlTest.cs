using Engine.Framework;
using Engine.Framework.Frames;
using Engine.Framework.Html;

namespace HtmlDemoApp;

/// <summary>
/// Simple HTML test frame for incremental testing.
/// Tests one feature at a time to identify issues.
/// </summary>
class SimpleHtmlTest : HtmlFrame
{
    public SimpleHtmlTest() : base()
    {
        Id = "simple-html-test";
        
        // Test 1: Basic text rendering (with explicit colors to debug)
        var html1 = @"
<html>
<body style=""background-color: white; color: black;"">
    <p>This is a simple paragraph.</p>
    <p>This is another paragraph.</p>
</body>
</html>";
        
        // Test 2: Basic styling
        // var html2 = @"
        // <html>
        // <body>
        //     <h1>Heading 1</h1>
        //     <h2>Heading 2</h2>
        //     <p>Normal paragraph text.</p>
        //     <p><strong>Bold text</strong> and <em>italic text</em>.</p>
        // </body>
        // </html>";
        
        // Test 3: Colors and backgrounds
        // var html3 = @"
        // <html>
        // <body>
        //     <p style=""color: red;"">Red text</p>
        //     <p style=""background-color: yellow;"">Yellow background</p>
        //     <p style=""color: blue; background-color: lightgray;"">Blue text on gray</p>
        // </body>
        // </html>";
        
        // Test 4: Layout (block vs inline)
        // var html4 = @"
        // <html>
        // <body>
        //     <div style=""background-color: lightblue; padding: 10px; margin: 10px;"">
        //         <p>Block element with padding and margin</p>
        //     </div>
        //     <p>Inline <span style=""background-color: yellow;"">span</span> in paragraph</p>
        // </body>
        // </html>";
        
        // Test 5: Borders
        // var html5 = @"
        // <html>
        // <body>
        //     <div style=""border: 2px solid black; padding: 10px; margin: 10px;"">
        //         Solid border
        //     </div>
        //     <div style=""border: 2px dashed red; padding: 10px; margin: 10px;"">
        //         Dashed border
        //     </div>
        // </body>
        // </html>";
        
        // Test 6: Lists
        // var html6 = @"
        // <html>
        // <body>
        //     <ul>
        //         <li>First item</li>
        //         <li>Second item</li>
        //         <li>Third item</li>
        //     </ul>
        //     <ol>
        //         <li>Numbered one</li>
        //         <li>Numbered two</li>
        //     </ol>
        // </body>
        // </html>";
        
        // Test 7: Complex layout
        // var html7 = @"
        // <html>
        // <body>
        //     <h1>Complex Layout Test</h1>
        //     <div style=""background: rgba(255, 0, 0, 0.2); padding: 15px; margin: 10px; border-left: 4px solid red;"">
        //         <strong>Alert Box:</strong> This is a styled div with a red border.
        //     </div>
        //     <p>You can scroll this page with the <strong>mouse wheel</strong>!</p>
        // </body>
        // </html>";
        
        // Switch between tests by changing which HTML is loaded
        // Test 1: Basic text (simplest)
        LoadHtml(html1);
        
        // Uncomment to test other features:
        // LoadHtml(html2); // Basic styling
        // LoadHtml(html3); // Colors and backgrounds
        // LoadHtml(html4); // Layout (block vs inline)
        // LoadHtml(html5); // Borders
        // LoadHtml(html6); // Lists
        // LoadHtml(html7); // Complex layout
    }
}
