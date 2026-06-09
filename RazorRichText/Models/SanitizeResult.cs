namespace RazorRichText.Models
{
    /// <summary>
    /// Immutable result returned by <see cref="Sanitizers.IHtmlSanitizerService.Sanitize(string)"/>.
    /// </summary>
    public sealed class SanitizeResult
    {
        /// <summary>The sanitised HTML string, safe to persist or render in a view.</summary>
        public string Html { get; init; } = string.Empty;

        /// <summary>
        /// <c>true</c> if any content was stripped or modified during sanitization.
        /// Useful for logging or audit trails.
        /// </summary>
        public bool WasModified { get; init; }

        /// <summary>
        /// Human-readable descriptions of each change made (e.g. "Removed tag &lt;script&gt;").
        /// Empty when <see cref="WasModified"/> is <c>false</c>.
        /// </summary>
        public IReadOnlyList<string> Changes { get; init; } = [];
    }

}
