using RazorRichText.Models;
using RazorRichText.Services;

namespace SampleMVC.Models
{
    public class TestViewModel
    {
        [RichText]
        [RequiredRichText]
        public string Content { get; set; } = SampleCopy.Article;

        [RichText]
        public string Note { get; set; } = string.Empty;

        public bool Saved { get; set; }
    }

    public static class SampleCopy
    {
        public const string Article = """
<h2>A quiet place to write</h2>
<p>RazorRichText is a MIT-licensed editor for ASP.NET Core. Bind it with <code>asp-for</code>, get sanitised HTML on POST, and restyle it with a handful of CSS variables.</p>
<ul>
<li>Slash commands — type <strong>/</strong></li>
<li>Markdown shortcuts — <code>#</code> then space</li>
<li>Autosave drafts to this browser</li>
</ul>
<blockquote><p>Keep the chrome out of the way until you need it.</p></blockquote>
""";
    }
}
