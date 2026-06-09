namespace RazorRichText.Models
{
    /// <summary>
    /// Immutable result returned by the <see cref="Converters.IContentConverter"/> methods.
    /// </summary>
    public sealed class ConversionResult
    {
        /// <summary>The converted content string.</summary>
        public string Content { get; init; } = string.Empty;

        /// <summary>The format of <see cref="Content"/>.</summary>
        public ContentFormat Format { get; init; }

        /// <summary><c>true</c> when the conversion completed without errors.</summary>
        public bool Success { get; init; }

        /// <summary>
        /// Error message when <see cref="Success"/> is <c>false</c>; otherwise <c>null</c>.
        /// </summary>
        public string? Error { get; init; }
    }

}
