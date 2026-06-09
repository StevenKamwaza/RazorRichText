using System.ComponentModel.DataAnnotations;
using HtmlAgilityPack;

namespace RazorRichText.Models
{

    /// <summary>
    /// Validates that a rich text field contains at least some meaningful text content.
    /// Unlike the built-in <see cref="RequiredAttribute"/>, this attribute is aware that
    /// an "empty" Quill editor still produces markup such as <c>&lt;p&gt;&lt;br&gt;&lt;/p&gt;</c>
    /// and correctly treats that as an empty value.
    /// </summary>
    /// <example>
    /// <code>
    /// [RequiredRichText(ErrorMessage = "Please enter some content.")]
    /// public string Body { get; set; } = string.Empty;
    /// </code>
    /// </example>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter,
        AllowMultiple = false)]
    public sealed class RequiredRichTextAttribute : ValidationAttribute
    {
        /// <summary>
        /// Initialises a new instance with the default error message template.
        /// </summary>
        public RequiredRichTextAttribute()
        {
            ErrorMessage = "The {0} field is required.";
        }

        /// <inheritdoc />
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            var html = value as string;

            // Null / completely empty string → invalid
            if (string.IsNullOrWhiteSpace(html))
                return new ValidationResult(FormatErrorMessage(validationContext.DisplayName));

            // Strip all HTML tags and check that real text remains
            var plainText = ExtractPlainText(html).Trim();

            if (string.IsNullOrWhiteSpace(plainText))
                return new ValidationResult(FormatErrorMessage(validationContext.DisplayName));

            return ValidationResult.Success;
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        /// <summary>
        /// Strips all HTML markup from <paramref name="html"/> and returns the inner text,
        /// decoding HTML entities along the way.
        /// </summary>
        private static string ExtractPlainText(string html)
        {
            var doc = new HtmlDocument();
            doc.LoadHtml(html);
            return HtmlEntity.DeEntitize(doc.DocumentNode.InnerText);
        }
    }

    /// <summary>
    /// Validates that a rich text field's plain-text character count does not exceed
    /// <see cref="MaxLength"/> characters. HTML tags are not counted — only the visible text.
    /// </summary>
    /// <example>
    /// <code>
    /// [MaxRichTextLength(5000, ErrorMessage = "Content must not exceed 5,000 characters.")]
    /// public string Body { get; set; } = string.Empty;
    /// </code>
    /// </example>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter,
        AllowMultiple = false)]
    public sealed class MaxRichTextLengthAttribute : ValidationAttribute
    {
        /// <summary>Maximum number of plain-text characters allowed.</summary>
        public int MaxLength { get; }

        /// <summary>
        /// Initialises the attribute with a maximum plain-text character length.
        /// </summary>
        /// <param name="maxLength">Maximum number of characters (must be &gt; 0).</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="maxLength"/> is less than 1.
        /// </exception>
        public MaxRichTextLengthAttribute(int maxLength)
        {
            if (maxLength < 1)
                throw new ArgumentOutOfRangeException(nameof(maxLength), "maxLength must be greater than zero.");

            MaxLength = maxLength;
            ErrorMessage = $"The {{0}} field must not exceed {maxLength:N0} characters.";
        }

        /// <inheritdoc />
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            var html = value as string;

            // Empty content is valid — use [RequiredRichText] to enforce non-empty
            if (string.IsNullOrWhiteSpace(html))
                return ValidationResult.Success;

            var plainText = ExtractPlainText(html);

            if (plainText.Length > MaxLength)
                return new ValidationResult(FormatErrorMessage(validationContext.DisplayName));

            return ValidationResult.Success;
        }

        private static string ExtractPlainText(string html)
        {
            var doc = new HtmlDocument();
            doc.LoadHtml(html);
            return HtmlEntity.DeEntitize(doc.DocumentNode.InnerText);
        }
    }

    /// <summary>
    /// Validates that a rich text field's plain-text character count is at least
    /// <see cref="MinLength"/> characters. HTML tags are not counted — only visible text.
    /// </summary>
    /// <example>
    /// <code>
    /// [MinRichTextLength(100, ErrorMessage = "Content must be at least 100 characters.")]
    /// public string Body { get; set; } = string.Empty;
    /// </code>
    /// </example>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter,
        AllowMultiple = false)]
    public sealed class MinRichTextLengthAttribute : ValidationAttribute
    {
        /// <summary>Minimum number of plain-text characters required.</summary>
        public int MinLength { get; }

        /// <summary>
        /// Initialises the attribute with a minimum plain-text character length.
        /// </summary>
        /// <param name="minLength">Minimum number of characters (must be &gt; 0).</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="minLength"/> is less than 1.
        /// </exception>
        public MinRichTextLengthAttribute(int minLength)
        {
            if (minLength < 1)
                throw new ArgumentOutOfRangeException(nameof(minLength), "minLength must be greater than zero.");

            MinLength = minLength;
            ErrorMessage = $"The {{0}} field must be at least {minLength:N0} characters.";
        }

        /// <inheritdoc />
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            var html = value as string;

            // Completely empty → fails min-length (use in combination with [RequiredRichText] if desired)
            var plainText = string.IsNullOrWhiteSpace(html)
                ? string.Empty
                : ExtractPlainText(html).Trim();

            if (plainText.Length < MinLength)
                return new ValidationResult(FormatErrorMessage(validationContext.DisplayName));

            return ValidationResult.Success;
        }

        private static string ExtractPlainText(string html)
        {
            var doc = new HtmlDocument();
            doc.LoadHtml(html);
            return HtmlEntity.DeEntitize(doc.DocumentNode.InnerText);
        }
    }

    /// <summary>
    /// Visual colour theme applied to the editor chrome (toolbar + borders).
    /// The underlying Quill.js surface adapts via injected CSS variables so
    /// each theme remains fully accessible.
    /// </summary>
    public enum RichTextTheme
    {
        /// <summary>
        /// Default white/light-grey theme — suitable for most page backgrounds.
        /// </summary>
        Light,

        /// <summary>
        /// Dark-mode theme using dark-charcoal backgrounds with light text.
        /// Recommended when embedding the editor in a dark-themed layout.
        /// </summary>
        Dark,

        /// <summary>
        /// High-contrast black-and-white theme designed for WCAG 2.1 AA/AAA
        /// accessibility requirements.
        /// </summary>
        HighContrast
    }

    /// <summary>
    /// Controls the physical position and display style of the editor toolbar.
    /// </summary>
    public enum ToolbarStyle
    {
        /// <summary>
        /// A fixed toolbar rendered immediately above the editor surface.
        /// Best for full-featured editing where all controls must be visible at all times.
        /// </summary>
        Standard,

        /// <summary>
        /// A compact toolbar that appears in a floating bubble above any selected text.
        /// Ideal for minimal/clean interfaces where the toolbar should be hidden until needed.
        /// Maps to Quill's built-in "bubble" theme.
        /// </summary>
        Bubble,

        /// <summary>
        /// No toolbar is rendered. Content can still be changed programmatically via
        /// the exposed Quill instance (<c>window.__rte[editorId]</c>) or keyboard shortcuts.
        /// </summary>
        None
    }

    /// <summary>
    /// Bitfield that controls which button groups appear in the <see cref="ToolbarStyle.Standard"/>
    /// toolbar. Combine flags with the bitwise OR operator:
    /// <code>ToolbarGroups.TextFormatting | ToolbarGroups.Lists | ToolbarGroups.History</code>
    /// </summary>
    [Flags]
    public enum ToolbarGroups
    {
        /// <summary>No toolbar groups — an empty toolbar bar is rendered.</summary>
        None = 0,

        /// <summary>Bold, Italic, Underline, Strikethrough buttons.</summary>
        TextFormatting = 1 << 0,

        /// <summary>Heading selector (H1–H4) and normal paragraph dropdown.</summary>
        HeadingStyles = 1 << 1,

        /// <summary>Ordered list, unordered list, and checkbox/to-do list buttons.</summary>
        Lists = 1 << 2,

        /// <summary>Text alignment selector: left, centre, right, justify.</summary>
        Alignment = 1 << 3,

        /// <summary>Insert / edit hyperlink button.</summary>
        Links = 1 << 4,

        /// <summary>
        /// Insert image button. When <see cref="RichTextEditorOptions.AllowImageUpload"/> is
        /// <c>true</c> an async upload to <see cref="RichTextEditorOptions.ImageUploadUrl"/> is
        /// used; otherwise the default Quill base-64 embed is used.
        /// </summary>
        Images = 1 << 5,

        /// <summary>Inline code and fenced code-block buttons.</summary>
        CodeBlocks = 1 << 6,

        /// <summary>Text colour picker and background/highlight colour picker.</summary>
        Colors = 1 << 7,

        /// <summary>Sub-script and super-script toggle buttons.</summary>
        Scripts = 1 << 8,

        /// <summary>Block-quote button.</summary>
        Blockquote = 1 << 9,

        /// <summary>Horizontal-rule (divider) insert button.</summary>
        HorizontalRule = 1 << 10,

        /// <summary>Undo and Redo buttons (backed by Quill's history module).</summary>
        History = 1 << 11,

        /// <summary>Clear-formatting button that strips all inline styles from the selection.</summary>
        ClearFormat = 1 << 12,

        /// <summary>Toggle-fullscreen button (expands the wrapper to fill the viewport).</summary>
        FullScreen = 1 << 13,

        /// <summary>
        /// Toggle HTML source-code view. Reveals a <c>&lt;textarea&gt;</c> showing the raw
        /// HTML so advanced users can hand-edit markup.
        /// </summary>
        SourceCode = 1 << 14,

        /// <summary>Character/word count display in the toolbar right-hand side.</summary>
        WordCount = 1 << 15,

        /// <summary>
        /// Convenience constant that enables every available toolbar group.
        /// Equivalent to OR-ing every individual flag together.
        /// </summary>
        All = ~0
    }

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

    // ─────────────────────────────────────────────────────────────────────────────
    //  Per-instance options
    // ─────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// All configuration options for a single rich text editor instance.
    /// Passed to both the TagHelper and the HtmlHelper overloads.
    /// Properties that are <c>null</c> (or 0 for integers) fall back to the
    /// values in <see cref="Configuration.RichTextGlobalOptions"/> that was
    /// registered via <c>AddRazorRichText()</c>.
    /// </summary>
    public sealed class RichTextEditorOptions
    {
        // ── Identity ──────────────────────────────────────────────────────────

        /// <summary>
        /// HTML <c>id</c> attribute for the editor wrapper element.
        /// Auto-generated from <see cref="Name"/> if not provided.
        /// Must be unique within the page when multiple editors are used.
        /// </summary>
        public string? Id { get; set; }

        /// <summary>
        /// The HTML form field <c>name</c> attribute on the hidden input.
        /// Should match the property name expected by the model binder
        /// (e.g. <c>"Content"</c> or <c>"Post.Body"</c>).
        /// </summary>
        public string? Name { get; set; }

        // ── Initial content ───────────────────────────────────────────────────

        /// <summary>
        /// Initial HTML content pre-loaded into the editor on page load.
        /// When binding with <c>asp-for</c> this is set automatically from
        /// the model value.
        /// </summary>
        public string? Value { get; set; }

        // ── Appearance ────────────────────────────────────────────────────────

        /// <summary>
        /// Placeholder text shown inside the editor when it is empty.
        /// Defaults to the global <see cref="Configuration.RichTextGlobalOptions.DefaultPlaceholder"/>.
        /// </summary>
        public string Placeholder { get; set; } = "Start typing…";

        /// <summary>
        /// Fixed height of the editor surface in pixels.
        /// Set to <c>0</c> for auto-grow behaviour (editor expands with content).
        /// Defaults to the global <see cref="Configuration.RichTextGlobalOptions.DefaultHeight"/>.
        /// </summary>
        public int Height { get; set; } = 300;

        /// <summary>
        /// Minimum height of the editor surface in pixels.
        /// Only meaningful when <see cref="Height"/> is <c>0</c> (auto-grow).
        /// </summary>
        public int MinHeight { get; set; } = 120;

        /// <summary>
        /// Maximum height of the editor surface in pixels.
        /// When exceeded a vertical scrollbar appears inside the editor.
        /// Set to <c>0</c> for no maximum.
        /// </summary>
        public int MaxHeight { get; set; } = 0;

        /// <summary>Visual colour theme. Defaults to <see cref="RichTextTheme.Light"/>.</summary>
        public RichTextTheme Theme { get; set; } = RichTextTheme.Light;

        /// <summary>
        /// Toolbar layout style.
        /// Defaults to <see cref="ToolbarStyle.Standard"/>.
        /// </summary>
        public ToolbarStyle ToolbarStyle { get; set; } = ToolbarStyle.Standard;

        /// <summary>
        /// Bitfield controlling which button groups are visible in the toolbar.
        /// Defaults to a sensible common subset defined in
        /// <see cref="Configuration.RichTextGlobalOptions.DefaultToolbarGroups"/>.
        /// </summary>
        public ToolbarGroups ToolbarGroups { get; set; } =
            ToolbarGroups.TextFormatting |
            ToolbarGroups.HeadingStyles |
            ToolbarGroups.Lists |
            ToolbarGroups.Links |
            ToolbarGroups.History |
            ToolbarGroups.ClearFormat;

        /// <summary>
        /// One or more additional CSS class names appended to the outermost wrapper
        /// <c>&lt;div&gt;</c> so you can apply project-specific styles.
        /// </summary>
        public string? CssClass { get; set; }

        // ── Behaviour ─────────────────────────────────────────────────────────

        /// <summary>
        /// Output serialisation format written to the hidden input on every change.
        /// Defaults to <see cref="ContentFormat.Html"/>.
        /// </summary>
        public ContentFormat OutputFormat { get; set; } = ContentFormat.Html;

        /// <summary>
        /// When <c>true</c> the editor is rendered in read-only mode.
        /// The toolbar is hidden and content cannot be edited by the user.
        /// Useful for review/preview contexts.
        /// </summary>
        public bool ReadOnly { get; set; } = false;

        /// <summary>
        /// Whether the browser's native spell-check is enabled inside the editor.
        /// </summary>
        public bool SpellCheck { get; set; } = true;

        // ── Validation ────────────────────────────────────────────────────────

        /// <summary>
        /// Adds the HTML <c>required</c> attribute to the hidden input so that
        /// HTML5 client-side validation blocks empty submissions.
        /// Pair with <see cref="RichTextValidationAttributes.RequiredRichTextAttribute"/> on
        /// the model property for server-side validation.
        /// </summary>
        public bool Required { get; set; } = false;

        // ── Image upload ──────────────────────────────────────────────────────

        /// <summary>
        /// When <c>true</c> clicking the image toolbar button opens a file-picker
        /// and POSTs the selected file to <see cref="ImageUploadUrl"/> via <c>fetch()</c>.
        /// The endpoint must return <c>{ "url": "…" }</c> JSON.
        /// When <c>false</c> Quill's default base-64 embed is used instead.
        /// </summary>
        public bool AllowImageUpload { get; set; } = false;

        /// <summary>
        /// Relative or absolute URL of the server endpoint that accepts image uploads.
        /// Only used when <see cref="AllowImageUpload"/> is <c>true</c>.
        /// Example: <c>"/api/images/upload"</c>
        /// </summary>
        public string? ImageUploadUrl { get; set; }

        /// <summary>
        /// Comma-separated MIME types accepted by the image file-picker.
        /// Example: <c>"image/jpeg,image/png,image/webp"</c>
        /// </summary>
        public string AcceptedImageTypes { get; set; } = "image/jpeg,image/png,image/gif,image/webp";

        /// <summary>
        /// Maximum allowed image file size in bytes. Validated client-side before upload.
        /// Default is 5 MB.
        /// </summary>
        public long MaxImageSizeBytes { get; set; } = 5 * 1024 * 1024;

        // ── Auto-save ─────────────────────────────────────────────────────────

        /// <summary>
        /// When <c>true</c> the editor content is periodically saved to
        /// <c>localStorage</c> using the editor's <see cref="Id"/> as the key.
        /// On page reload, unsaved content is automatically restored if the
        /// hidden input is empty (i.e. no server-side value was provided).
        /// </summary>
        public bool AutoSave { get; set; } = false;

        /// <summary>
        /// Interval in milliseconds between automatic localStorage saves.
        /// Only relevant when <see cref="AutoSave"/> is <c>true</c>.
        /// Default is 30 000 ms (30 seconds).
        /// </summary>
        public int AutoSaveIntervalMs { get; set; } = 30_000;

        // ── JavaScript callbacks ───────────────────────────────────────────────

        /// <summary>
        /// Name of a globally-scoped JavaScript function to call whenever the
        /// editor content changes. Signature:
        /// <code>function myCallback(html: string, quill: Quill, editorId: string): void</code>
        /// </summary>
        public string? OnChangeCallback { get; set; }

        /// <summary>
        /// Name of a globally-scoped JavaScript function to call once the Quill
        /// instance has been fully initialised. Signature:
        /// <code>function myReady(quill: Quill, editorId: string): void</code>
        /// </summary>
        public string? OnReadyCallback { get; set; }

        // ── Sanitization overrides ────────────────────────────────────────────

        /// <summary>
        /// Per-instance override for the set of HTML tags that are allowed after
        /// server-side sanitization. When <c>null</c> the global allow-list from
        /// <see cref="Configuration.RichTextGlobalOptions.AllowedTags"/> is used.
        /// </summary>
        public IEnumerable<string>? AllowedTags { get; set; }

        /// <summary>
        /// Per-instance override for the set of HTML attributes that are allowed
        /// after server-side sanitization. When <c>null</c> the global allow-list
        /// from <see cref="Configuration.RichTextGlobalOptions.AllowedAttributes"/> is used.
        /// </summary>
        public IEnumerable<string>? AllowedAttributes { get; set; }

        // ── Misc ──────────────────────────────────────────────────────────────

        /// <summary>
        /// BCP-47 locale code used for any localised UI strings injected by the library.
        /// Currently reserved for future localisation support.
        /// Example: <c>"en"</c>, <c>"fr"</c>, <c>"de"</c>.
        /// </summary>
        public string Locale { get; set; } = "en";

        /// <summary>
        /// Additional HTML attributes merged onto the hidden <c>&lt;input&gt;</c> element.
        /// Useful for adding <c>data-*</c> attributes or custom validation hooks.
        /// Example: <c>new Dictionary&lt;string, string&gt; { ["data-val"] = "true" }</c>
        /// </summary>
        public IDictionary<string, string>? HtmlAttributes { get; set; }
    }

    // ─────────────────────────────────────────────────────────────────────────────
    //  Result objects
    // ─────────────────────────────────────────────────────────────────────────────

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
