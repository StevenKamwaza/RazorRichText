namespace RazorRichText.Models
{
    /// <summary>
    /// Specifies the serialisation format that is written to the hidden
    /// <c>&lt;input&gt;</c> field (and therefore the value received by the controller
    /// on form POST).
    /// </summary>
    public enum ContentFormat
    {
        /// <summary>
        /// Sanitised HTML string. This is the default and the most interoperable format.
        /// Always pass the value through <see cref="Sanitizers.IHtmlSanitizerService"/>
        /// before persisting to a database.
        /// </summary>
        Html,

        /// <summary>
        /// CommonMark-compatible Markdown string produced by converting the editor's
        /// HTML via <see cref="Converters.IContentConverter.HtmlToMarkdown"/>.
        /// </summary>
        Markdown,

        /// <summary>
        /// Quill Delta JSON — the native Quill operational-transform document format.
        /// Use this when you need to round-trip content back into a Quill editor without
        /// any loss of formatting metadata.
        /// </summary>
        Delta,

        /// <summary>
        /// Plain text with all HTML tags stripped. Useful for search indexing or
        /// excerpt generation.
        /// </summary>
        PlainText
    }

}
