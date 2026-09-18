namespace RazorRichText.Snippets
{
    public sealed class RichTextSnippet
    {
        public required string Id { get; init; }
        public required string Label { get; init; }
        public required string Html { get; init; }
        public string? SlashTrigger { get; init; }
    }

    public interface IRichTextSnippetProvider
    {
        IReadOnlyList<RichTextSnippet> GetSnippets();
    }

    public sealed class DefaultRichTextSnippetProvider : IRichTextSnippetProvider
    {
        public IReadOnlyList<RichTextSnippet> GetSnippets() =>
        [
            new() { Id = "h2", Label = "Heading 2", SlashTrigger = "h2", Html = "<h2></h2>" },
            new() { Id = "quote", Label = "Quote", SlashTrigger = "quote", Html = "<blockquote><p></p></blockquote>" },
            new() { Id = "code", Label = "Code block", SlashTrigger = "code", Html = "<pre><code></code></pre>" }
        ];
    }
}
