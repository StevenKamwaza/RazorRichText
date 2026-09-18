using RazorRichText.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace RazorRichText.Configuration
{
    /// <summary>
    /// Application-wide default settings for all rich text editor instances.
    /// Register these via <c>builder.Services.AddRazorRichText(opts => { … })</c>
    /// in <c>Program.cs</c>, or bind from <c>appsettings.json</c> by calling
    /// <c>builder.Services.AddRazorRichText(configuration)</c>.
    /// </summary>
    /// <remarks>
    /// Per-instance options set on the TagHelper or HtmlHelper override these defaults
    /// for that single editor without affecting any other editors on the page.
    /// </remarks>
    public sealed class RichTextGlobalOptions
    {
        //  Default appearance 

        /// <summary>
        /// Default visual theme applied to every editor instance that does not
        /// specify its own <see cref="RichTextEditorOptions.Theme"/>.
        /// </summary>
        public RichTextTheme DefaultTheme { get; set; } = RichTextTheme.Light;

        /// <summary>
        /// Default toolbar layout applied to every editor instance that does not
        /// specify its own <see cref="RichTextEditorOptions.ToolbarStyle"/>.
        /// </summary>
        public ToolbarStyle DefaultToolbarStyle { get; set; } = ToolbarStyle.Slash;

        /// <summary>
        /// Default set of toolbar button groups shown in every editor instance
        /// that does not specify its own <see cref="RichTextEditorOptions.ToolbarGroups"/>.
        /// </summary>
        public ToolbarGroups DefaultToolbarGroups { get; set; } =
            ToolbarGroups.TextFormatting |
            ToolbarGroups.HeadingStyles |
            ToolbarGroups.Lists |
            ToolbarGroups.Links |
            ToolbarGroups.History |
            ToolbarGroups.ClearFormat;

        /// <summary>
        /// Default editor surface height in pixels.
        /// Set to <c>0</c> for auto-grow (no fixed height).
        /// </summary>
        public int DefaultHeight { get; set; } = 300;

        /// <summary>
        /// Default placeholder text shown inside an empty editor.
        /// Can be overridden per-instance with <see cref="RichTextEditorOptions.Placeholder"/>.
        /// </summary>
        public string DefaultPlaceholder { get; set; } = "Start typing…";

        /// <summary>
        /// Default output format written to the hidden form field on every change.
        /// </summary>
        public ContentFormat DefaultOutputFormat { get; set; } = ContentFormat.Html;

        //  Sanitization 

        /// <summary>
        /// When <c>true</c> (the default) the <see cref="Services.RichTextModelBinder"/>
        /// automatically sanitises HTML on every POST before the value reaches the action.
        /// Disable only if you are doing sanitization yourself downstream.
        /// </summary>
        public bool SanitizeByDefault { get; set; } = true;

        /// <summary>
        /// The set of HTML tag names that are permitted after server-side sanitization.
        /// Any tag not in this list is stripped from the output.
        /// Add or remove entries to tighten or relax the policy for your application.
        /// </summary>
        public IList<string> AllowedTags { get; set; } = new List<string>
        {
            // Block elements
            "p", "div", "section", "article",
            // Headings
            "h1", "h2", "h3", "h4", "h5", "h6",
            // Inline formatting
            "strong", "b", "em", "i", "u", "s", "del", "ins", "mark", "sub", "sup",
            // Code
            "code", "pre", "kbd", "samp",
            // Lists
            "ul", "ol", "li",
            // Quotes & separators
            "blockquote", "hr", "br",
            // Media & links
            "a", "img", "figure", "figcaption", "iframe", "video", "source",
            // Tables
            "table", "thead", "tbody", "tfoot", "tr", "th", "td", "caption",
            // Misc
            "span"
        };

        /// <summary>
        /// The set of HTML attribute names that are permitted after server-side sanitization.
        /// Any attribute not in this list is stripped from the output.
        /// The wildcard syntax <c>"data-*"</c> permits all <c>data-</c> prefixed attributes.
        /// </summary>
        public IList<string> AllowedAttributes { get; set; } = new List<string>
        {
            // Links / media
            "href", "src", "srcset", "alt", "title", "allowfullscreen", "frameborder", "controls",
            // Dimensions
            "width", "height",
            // Link behaviour
            "target", "rel",
            // Table layout
            "colspan", "rowspan", "scope",
            // Styling (CSS properties within style are further filtered by AllowedCssProperties)
            "style",
            // Accessibility
            "lang", "dir", "aria-label", "aria-describedby", "role",
            // Custom data attributes (wildcard)
            "data-*",
            // CSS class (for syntax highlighting etc.)
            "class"
        };

        /// <summary>
        /// CSS property names permitted inside <c>style</c> attributes after sanitization.
        /// Properties not in this list are stripped even if the <c>style</c> attribute itself
        /// is in <see cref="AllowedAttributes"/>.
        /// </summary>
        public IList<string> AllowedCssProperties { get; set; } = new List<string>
        {
            "color", "background-color",
            "font-size", "font-weight", "font-style", "font-family",
            "text-align", "text-decoration", "text-indent",
            "line-height", "letter-spacing",
            "margin", "margin-top", "margin-bottom", "margin-left", "margin-right",
            "padding", "padding-top", "padding-bottom", "padding-left", "padding-right",
            "border", "border-color", "border-radius", "border-style", "border-width",
            "width", "max-width", "height",
            "list-style-type",
            "vertical-align"
        };

        /// <summary>
        /// When <c>true</c> (the default) Microsoft Word paste artefacts
        /// (conditional comments, <c>mso-*</c> styles, etc.) are stripped from
        /// content when the user pastes from Word or Outlook.
        /// </summary>
        public bool CleanPasteFromWord { get; set; } = true;

        /// <summary>
        /// Maximum plain-text character count enforced globally across all editors.
        /// A value of <c>0</c> means no limit.
        /// Can be overridden at the field level using
        /// <see cref="RichTextValidationAttributes.MaxRichTextLengthAttribute"/>.
        /// </summary>
        public int MaxContentLength { get; set; } = 0;

        //  Assets 

        /// <summary>
        /// When <c>true</c> (the default) the library automatically injects
        /// Quill CSS and JS <c>&lt;link&gt;</c>/<c>&lt;script&gt;</c> tags into
        /// every page that contains at least one editor.
        /// Set to <c>false</c> if you bundle Quill yourself (e.g. via webpack/esbuild)
        /// to avoid loading it twice.
        /// </summary>
        public bool AutoIncludeScripts { get; set; } = true;

        /// <summary>
        /// CDN URL for the Quill JavaScript bundle.
        /// Override to point at a self-hosted copy or a different CDN.
        /// </summary>
        public string QuillJsCdnUrl { get; set; } =
            "https://cdn.jsdelivr.net/npm/quill@1.3.7/dist/quill.min.js";

        /// <summary>
        /// CDN URL for the Quill "snow" theme CSS (used by <see cref="ToolbarStyle.Standard"/>).
        /// </summary>
        public string QuillSnowCssCdnUrl { get; set; } =
            "https://cdn.jsdelivr.net/npm/quill@1.3.7/dist/quill.snow.css";

        /// <summary>
        /// CDN URL for the Quill "bubble" theme CSS (used by <see cref="ToolbarStyle.Bubble"/>).
        /// </summary>
        public string QuillBubbleCssCdnUrl { get; set; } =
            "https://cdn.jsdelivr.net/npm/quill@1.3.7/dist/quill.bubble.css";

        /// <summary>
        /// Optional Content-Security-Policy nonce value injected into every
        /// <c>&lt;script&gt;</c> and <c>&lt;style&gt;</c> tag emitted by the library.
        /// Set this to the per-request nonce generated by your CSP middleware.
        /// </summary>
        public string? CspNonce { get; set; }

        public EditorAppearance DefaultAppearance { get; set; } = EditorAppearance.Themed;

        public EditorDensity DefaultDensity { get; set; } = EditorDensity.Comfortable;

        public ToolbarPreset DefaultPreset { get; set; } = ToolbarPreset.Blog;

        public bool FollowColorScheme { get; set; } = true;

        public EditorModules EnabledModules { get; set; } =
            EditorModules.Tables | EditorModules.Mentions | EditorModules.Snippets;

        public bool UseEmbeddedAssets { get; set; } = true;

        public string EmbeddedAssetPath { get; set; } = "/_razor-rich-text";

        public bool MarkdownShortcuts { get; set; } = true;
    }

}
