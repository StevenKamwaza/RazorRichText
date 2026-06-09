using System.Text.RegularExpressions;
using Ganss.Xss;
using HtmlAgilityPack;
using Microsoft.Extensions.Options;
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
    }

    /// <summary>
    /// Default implementation of <see cref="IHtmlSanitizerService"/>.
    /// Registered as a transient service by <see cref="Extensions.ServiceCollectionExtensions.AddRazorRichText(Microsoft.Extensions.DependencyInjection.IServiceCollection)"/>.
    /// </summary>
    public sealed class HtmlSanitizerService : IHtmlSanitizerService
    {
        // Compiled regex for stripping MS Word conditional comments:  <!--[if …]>…<![endif]-->
        private static readonly Regex WordConditionalCommentRegex = new(
            @"<!--\[if[^\]]*\]>.*?<!\[endif\]-->",
            RegexOptions.Singleline | RegexOptions.Compiled | RegexOptions.IgnoreCase);

        // Compiled regex for stripping mso-* CSS declarations inside style attributes
        private static readonly Regex MsoStyleRegex = new(
            @"\s*mso-[a-z\-]+\s*:[^;""]*;?",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        // Compiled regex for removing leftover empty style attributes
        private static readonly Regex EmptyStyleAttributeRegex = new(
            @"\s*style\s*=\s*""\s*""",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private readonly RichTextGlobalOptions _options;

        /// <summary>
        /// Initialises the service with application-wide options.
        /// </summary>
        /// <param name="options">Global configuration injected via the options pattern.</param>
        public HtmlSanitizerService(IOptions<RichTextGlobalOptions> options)
        {
            _options = options.Value;
        }

        /// <inheritdoc />
        public SanitizeResult Sanitize(string? html)
            => Sanitize(html, allowedTags: null, allowedAttributes: null);

        /// <inheritdoc />
        public SanitizeResult Sanitize(
            string? html,
            IEnumerable<string>? allowedTags,
            IEnumerable<string>? allowedAttributes)
        {
            // Guard: return empty result for null / whitespace input
            if (string.IsNullOrWhiteSpace(html))
                return new SanitizeResult { Html = string.Empty, WasModified = false };

            var changes = new List<string>();

            // Build a Ganss sanitizer configured with our allow-lists
            var sanitizer = BuildSanitizer(allowedTags, allowedAttributes, changes);

            // Run Ganss sanitization
            var sanitized = sanitizer.Sanitize(html);

            // Optional: strip MS Word artefacts from pasted content
            if (_options.CleanPasteFromWord)
                sanitized = CleanWordPaste(sanitized);

            return new SanitizeResult
            {
                Html = sanitized,
                WasModified = sanitized != html || changes.Count > 0,
                Changes = changes.AsReadOnly()
            };
        }

        /// <inheritdoc />
        public string StripAllTags(string? html)
        {
            if (string.IsNullOrWhiteSpace(html)) return string.Empty;

            var doc = new HtmlDocument();
            doc.LoadHtml(html);

            // InnerText strips tags; DeEntitize decodes &amp; &lt; etc.
            return HtmlEntity.DeEntitize(doc.DocumentNode.InnerText);
        }

        /// <inheritdoc />
        public bool IsSafe(string? html)
        {
            if (string.IsNullOrWhiteSpace(html)) return true;
            var result = Sanitize(html);
            return !result.WasModified;
        }

        // ─── Private helpers ──────────────────────────────────────────────────────

        /// <summary>
        /// Builds and configures a <see cref="HtmlSanitizer"/> instance from the
        /// global options and any per-call overrides.
        /// </summary>
        private HtmlSanitizer BuildSanitizer(
            IEnumerable<string>? allowedTagsOverride,
            IEnumerable<string>? allowedAttributesOverride,
            List<string> changes)
        {
            var sanitizer = new HtmlSanitizer();

            // ── Allowed tags ──────────────────────────────────────────────────
            sanitizer.AllowedTags.Clear();
            var tags = allowedTagsOverride ?? _options.AllowedTags;
            foreach (var tag in tags)
                sanitizer.AllowedTags.Add(tag.ToLowerInvariant());

            // ── Allowed attributes ────────────────────────────────────────────
            sanitizer.AllowedAttributes.Clear();
            var attrs = allowedAttributesOverride ?? _options.AllowedAttributes;
            foreach (var attr in attrs)
                sanitizer.AllowedAttributes.Add(attr.ToLowerInvariant());

            // ── Allowed CSS properties (within style="…") ────────────────────
            sanitizer.AllowedCssProperties.Clear();
            foreach (var prop in _options.AllowedCssProperties)
                sanitizer.AllowedCssProperties.Add(prop.ToLowerInvariant());

            // ── Allowed URI schemes ───────────────────────────────────────────
            sanitizer.AllowedSchemes.Clear();
            sanitizer.AllowedSchemes.Add("https");
            sanitizer.AllowedSchemes.Add("http");
            sanitizer.AllowedSchemes.Add("mailto");
            sanitizer.AllowedSchemes.Add("tel");
            // Note: "javascript:" is intentionally NOT in this list

            // ── Change-tracking event handlers ────────────────────────────────
            // These fire when Ganss removes a disallowed tag or attribute
            sanitizer.RemovingTag += (_, e) =>
            {
                changes.Add($"Removed disallowed tag: <{e.Tag.TagName}>");
            };

            sanitizer.RemovingAttribute += (_, e) =>
            {
                changes.Add($"Removed disallowed attribute '{e.Attribute.Name}' from <{e.Tag.TagName}>");
            };

            sanitizer.RemovingStyle += (_, e) =>
            {
                changes.Add($"Removed disallowed CSS property '{e.Style.Name}' from <{e.Tag.TagName}>");
            };

            return sanitizer;
        }

        /// <summary>
        /// Removes Microsoft Word-specific markup from pasted content, including:
        /// conditional comments, <c>mso-*</c> CSS properties, and empty style attributes.
        /// </summary>
        private static string CleanWordPaste(string html)
        {
            // Remove  <!--[if gte mso 9]>…<![endif]--> conditional blocks
            html = WordConditionalCommentRegex.Replace(html, string.Empty);

            // Remove mso-* CSS declarations (e.g. mso-font-charset:0; mso-fareast-language:EN-US)
            html = MsoStyleRegex.Replace(html, string.Empty);

            // Remove style="" attributes that are now empty after stripping mso-* properties
            html = EmptyStyleAttributeRegex.Replace(html, string.Empty);

            return html;
        }
    }

}
