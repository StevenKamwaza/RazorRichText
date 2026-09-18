using RazorRichText.Configuration;
using RazorRichText.Models;

namespace RazorRichText.Sanitizers
{
    /// <summary>
    /// Provides server-side HTML sanitization for rich text content submitted
    /// by end users. Strips dangerous tags, disallowed attributes, unsafe URL
    /// schemes, and optionally cleans Microsoft Word paste artefacts.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Always call this service before persisting rich text to a database or
    /// rendering it with <c>@Html.Raw()</c>. Never rely solely on client-side
    /// sanitization.
    /// </para>
    /// <para>
    /// The service uses <see href="https://github.com/mganss/HtmlSanitizer">Ganss.Xss</see>
    /// under the hood. Configure allowed tags, attributes, and CSS properties globally
    /// via <see cref="RichTextGlobalOptions"/> or override per call using the overloads
    /// that accept explicit allow-lists.
    /// </para>
    /// </remarks>
    public interface IHtmlSanitizerService
    {
        /// <summary>
        /// Sanitises <paramref name="html"/> using the application-wide allow-lists
        /// configured in <see cref="RichTextGlobalOptions"/>.
        /// </summary>
        /// <param name="html">Raw HTML string from user input. May be <c>null</c> or empty.</param>
        /// <returns>A <see cref="SanitizeResult"/> containing the safe HTML and change log.</returns>
        SanitizeResult Sanitize(string? html);

        /// <summary>
        /// Sanitises <paramref name="html"/> using the supplied per-call allow-lists,
        /// falling back to the global defaults for any parameter that is <c>null</c>.
        /// </summary>
        /// <param name="html">Raw HTML string from user input.</param>
        /// <param name="allowedTags">
        /// Explicit set of permitted HTML tag names, or <c>null</c> to use the global default.
        /// </param>
        /// <param name="allowedAttributes">
        /// Explicit set of permitted HTML attribute names, or <c>null</c> to use the global default.
        /// </param>
        /// <returns>A <see cref="SanitizeResult"/> containing the safe HTML and change log.</returns>
        SanitizeResult Sanitize(
            string? html,
            IEnumerable<string>? allowedTags,
            IEnumerable<string>? allowedAttributes);

        /// <summary>
        /// Strips all HTML markup from <paramref name="html"/> and returns the
        /// plain text with HTML entities decoded.
        /// </summary>
        /// <param name="html">HTML string to strip. May be <c>null</c> or empty.</param>
        /// <returns>Plain text string.</returns>
        string StripAllTags(string? html);

        /// <summary>
        /// Returns <c>true</c> if <paramref name="html"/> would pass sanitization
        /// without any modifications, i.e. it is already "clean".
        /// </summary>
        /// <param name="html">HTML string to test.</param>
        bool IsSafe(string? html);

        SanitizeResult SanitizeEmail(string? html);
    }

}
