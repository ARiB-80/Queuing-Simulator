using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace QueuingSimulator.Web.Components;

/// <summary>
/// Renders an SVG &lt;text&gt; element. Razor reserves the &lt;text&gt; tag, so it is emitted from C# instead.
/// </summary>
public sealed class SvgText : ComponentBase
{
    [Parameter] public string X { get; set; } = "0";
    [Parameter] public string Y { get; set; } = "0";
    [Parameter] public string? Class { get; set; }
    [Parameter] public string? Anchor { get; set; }
    [Parameter] public string Value { get; set; } = "";

    protected override void BuildRenderTree(RenderTreeBuilder b)
    {
        b.OpenElement(0, "text");
        b.AddAttribute(1, "x", X);
        b.AddAttribute(2, "y", Y);
        if (Class is not null) b.AddAttribute(3, "class", Class);
        if (Anchor is not null) b.AddAttribute(4, "text-anchor", Anchor);
        b.AddContent(5, Value);
        b.CloseElement();
    }
}
