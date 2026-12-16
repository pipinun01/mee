using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Portfolio.Web.Content;

/// <summary>
/// &lt;span l="@text"&gt;&lt;/span&gt; → &lt;span data-uz="…" data-ru="…" data-en="…"&gt;русский текст&lt;/span&gt;.
/// Сервер отдаёт русский текст, site.js переключает язык по data-uz/data-ru/data-en.
/// </summary>
[HtmlTargetElement(Attributes = "l")]
public sealed class LocTagHelper : TagHelper
{
    [HtmlAttributeName("l")]
    public L? Text { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        if (Text is null)
        {
            output.SuppressOutput();
            return;
        }
        output.Attributes.SetAttribute("data-uz", Text.Uz);
        output.Attributes.SetAttribute("data-ru", Text.Ru);
        output.Attributes.SetAttribute("data-en", Text.En);
        output.Content.SetContent(Text.Ru);
    }
}
