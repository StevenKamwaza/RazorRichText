using RazorRichText.Models;

namespace RazorRichText.Converters
{
    /// <summary>
    /// Converts rich text content between <see cref="ContentFormat"/> formats.
    /// </summary>
    /// <remarks>
    /// All conversions are one-way transformations; round-tripping (e.g. HTML → Markdown → HTML)
    /// may result in minor formatting differences because HTML is richer than CommonMark Markdown.
    /// </remarks>
    public interface IContentConverter
    {
        /// <summary>
        /// Converts an HTML string to CommonMark-compatible Markdown.
        /// </summary>
        /// <param name="html">HTML input. May be <c>null</c> or empty.</param>
        /// <returns>A <see cref="ConversionResult"/> with the Markdown string on success.</returns>
        ConversionResult HtmlToMarkdown(string? html);

        /// <summary>
        /// Converts a Markdown string to HTML using the Markdig extended CommonMark pipeline.
        /// </summary>
        /// <param name="markdown">Markdown input. May be <c>null</c> or empty.</param>
        /// <returns>A <see cref="ConversionResult"/> with the HTML string on success.</returns>
        ConversionResult MarkdownToHtml(string? markdown);

        /// <summary>
        /// Strips all HTML tags from <paramref name="html"/> and returns plain text
        /// with HTML entities decoded and sensible line breaks inserted at block elements.
        /// </summary>
        /// <param name="html">HTML input. May be <c>null</c> or empty.</param>
        /// <returns>A <see cref="ConversionResult"/> with the plain-text string on success.</returns>
        ConversionResult HtmlToPlainText(string? html);

        /// <summary>
        /// Converts content from one <see cref="ContentFormat"/> to another.
        /// </summary>
        /// <param name="content">Source content string.</param>
        /// <param name="from">Format of <paramref name="content"/>.</param>
        /// <param name="to">Target format.</param>
        /// <returns>A <see cref="ConversionResult"/> with the converted content on success.</returns>
        ConversionResult Convert(string? content, ContentFormat from, ContentFormat to);

        /// <summary>
        /// Extracts a plain-text excerpt from an HTML string, truncated at a word boundary.
        /// Suitable for SEO meta-descriptions, search result previews, and feed summaries.
        /// </summary>
        /// <param name="html">HTML to extract from. May be <c>null</c> or empty.</param>
        /// <param name="maxLength">
        /// Maximum length of the returned excerpt in characters (default 160).
        /// An ellipsis character is appended when truncation occurs.
        /// </param>
        /// <returns>Plain-text excerpt, at most <paramref name="maxLength"/> characters long.</returns>
        string GetExcerpt(string? html, int maxLength = 160);

        /// <summary>
        /// Counts the number of words in an HTML string by stripping tags first.
        /// </summary>
        /// <param name="html">HTML input. May be <c>null</c> or empty.</param>
        /// <returns>Word count as a non-negative integer.</returns>
        int CountWords(string? html);
    }

}
