using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using RazorRichText.Configuration;
using RazorRichText.Models;
using RazorRichText.Services;
using System.Text.RegularExpressions;

namespace RazorRichText.Helpers
{
    /// <summary>
    /// A Razor TagHelper that renders a fully functional rich text editor widget.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Register the TagHelper in <c>_ViewImports.cshtml</c>:
    /// <code>@addTagHelper *, RazorRichText</code>
    /// </para>
    /// <para>
    /// All <c>rte-*</c> attributes are optional.  When omitted they fall back to
    /// the global defaults configured via <c>builder.Services.AddRazorRichText(opts => …)</c>.
    /// </para>
    /// <para>
    /// The TagHelper targets the custom element name <c>&lt;rich-text-editor&gt;</c>.
    /// That element is completely replaced in the rendered output; no wrapper tag is emitted.
    /// </para>
    /// </remarks>
    [HtmlTargetElement("rich-text-editor")]
    public sealed class RichTextEditorTagHelper : TagHelper
    {
        //  Private dependencies 

        private readonly IEditorRenderService _renderService;
        private readonly RichTextGlobalOptions _globalOptions;

        // Regex for sanitising a model-expression name into a valid HTML id value
        private static readonly Regex InvalidIdCharsRegex =
            new(@"[^a-zA-Z0-9_]", RegexOptions.Compiled);

        //  asp-for model binding 

        /// <summary>
        /// Binds the editor to a model property using a strongly-typed expression.
        /// When set, <see cref="Name"/> and <see cref="Value"/> are derived automatically
        /// from the model metadata unless explicitly overridden.
        /// </summary>
        /// <example><code>&lt;rich-text-editor asp-for="Body" /&gt;</code></example>
        [HtmlAttributeName("asp-for")]
        public ModelExpression? For { get; set; }

        //  Identity 

        /// <summary>
        /// Explicit HTML <c>id</c> for the editor wrapper element.
        /// Auto-derived from <see cref="For"/> or a GUID when not supplied.
        /// </summary>
        [HtmlAttributeName("rte-id")]
        public string? EditorId { get; set; }

        //  Appearance 

        /// <summary>
        /// Placeholder text shown when the editor is empty.
        /// Overrides <see cref="RichTextGlobalOptions.DefaultPlaceholder"/>.
        /// </summary>
        [HtmlAttributeName("rte-placeholder")]
        public string? Placeholder { get; set; }

        /// <summary>
        /// Fixed height of the editor surface in pixels.
        /// Set to <c>0</c> for auto-grow.
        /// Overrides <see cref="RichTextGlobalOptions.DefaultHeight"/>.
        /// </summary>
        [HtmlAttributeName("rte-height")]
        public int? Height { get; set; }

        /// <summary>Minimum height in pixels (used when <c>rte-height="0"</c>).</summary>
        [HtmlAttributeName("rte-min-height")]
        public int? MinHeight { get; set; }

        /// <summary>Maximum height in pixels before a scrollbar appears. <c>0</c> = unlimited.</summary>
        [HtmlAttributeName("rte-max-height")]
        public int? MaxHeight { get; set; }

        /// <summary>
        /// Visual theme. One of: <c>Light</c>, <c>Dark</c>, <c>HighContrast</c>.
        /// Overrides <see cref="RichTextGlobalOptions.DefaultTheme"/>.
        /// </summary>
        [HtmlAttributeName("rte-theme")]
        public RichTextTheme? Theme { get; set; }

        /// <summary>
        /// Toolbar layout. One of: <c>Standard</c>, <c>Bubble</c>, <c>None</c>.
        /// Overrides <see cref="RichTextGlobalOptions.DefaultToolbarStyle"/>.
        /// </summary>
        [HtmlAttributeName("rte-toolbar")]
        public ToolbarStyle? ToolbarStyle { get; set; }

        /// <summary>
        /// Comma-separated list of <see cref="ToolbarGroups"/> flags, or the special value
        /// <c>All</c> to show every group.
        /// Example: <c>rte-toolbar-groups="TextFormatting,Lists,Links,History"</c>
        /// Overrides <see cref="RichTextGlobalOptions.DefaultToolbarGroups"/>.
        /// </summary>
        [HtmlAttributeName("rte-toolbar-groups")]
        public ToolbarGroups? ToolbarGroups { get; set; }

        /// <summary>
        /// Additional CSS class names appended to the outermost wrapper element.
        /// </summary>
        [HtmlAttributeName("rte-css-class")]
        public string? CssClass { get; set; }

        //  Behaviour 

        /// <summary>
        /// Output format written to the hidden input on each change.
        /// One of: <c>Html</c>, <c>Markdown</c>, <c>Delta</c>, <c>PlainText</c>.
        /// </summary>
        [HtmlAttributeName("rte-output-format")]
        public ContentFormat? OutputFormat { get; set; }

        /// <summary>
        /// When <c>true</c>, renders the editor in read-only mode (no toolbar).
        /// </summary>
        [HtmlAttributeName("rte-readonly")]
        public bool? ReadOnly { get; set; }

        /// <summary>
        /// Enables or disables the browser's native spell-check inside the editor.
        /// Defaults to <c>true</c>.
        /// </summary>
        [HtmlAttributeName("rte-spellcheck")]
        public bool? SpellCheck { get; set; }

        //  Validation 

        /// <summary>
        /// Adds the HTML5 <c>required</c> attribute to the hidden input.
        /// Combine with <c>[RequiredRichText]</c> on the model property for
        /// server-side enforcement.
        /// </summary>
        [HtmlAttributeName("rte-required")]
        public bool? Required { get; set; }

        //  Image upload 

        /// <summary>
        /// When <c>true</c> clicking the image toolbar button opens a file-picker
        /// and uploads the image to <see cref="ImageUploadUrl"/>.
        /// Requires <see cref="ImageUploadUrl"/> to be set.
        /// </summary>
        [HtmlAttributeName("rte-allow-images")]
        public bool? AllowImageUpload { get; set; }

        /// <summary>
        /// Server endpoint URL that accepts <c>multipart/form-data</c> image uploads
        /// and returns <c>{ "url": "…" }</c> JSON.
        /// Only used when <see cref="AllowImageUpload"/> is <c>true</c>.
        /// </summary>
        [HtmlAttributeName("rte-image-url")]
        public string? ImageUploadUrl { get; set; }

        //  Auto-save 

        /// <summary>
        /// When <c>true</c>, periodically saves editor content to <c>localStorage</c>
        /// and restores it on page reload.
        /// </summary>
        [HtmlAttributeName("rte-autosave")]
        public bool? AutoSave { get; set; }

        /// <summary>
        /// Interval in milliseconds between auto-saves.
        /// Only relevant when <see cref="AutoSave"/> is <c>true</c>.
        /// Defaults to <c>30000</c> (30 seconds).
        /// </summary>
        [HtmlAttributeName("rte-autosave-interval")]
        public int? AutoSaveIntervalMs { get; set; }

        //  JavaScript callbacks 

        /// <summary>
        /// Name of a globally-scoped JavaScript function called on every content change.
        /// Signature: <c>function(html, quill, editorId)</c>
        /// </summary>
        [HtmlAttributeName("rte-onchange")]
        public string? OnChangeCallback { get; set; }

        /// <summary>
        /// Name of a globally-scoped JavaScript function called once the editor is ready.
        /// Signature: <c>function(quill, editorId)</c>
        /// </summary>
        [HtmlAttributeName("rte-onready")]
        public string? OnReadyCallback { get; set; }

        [HtmlAttributeName("rte-sticky-toolbar")]
        public bool? StickyToolbar { get; set; }

        [HtmlAttributeName("rte-status-bar")]
        public bool? ShowStatusBar { get; set; }

        [HtmlAttributeName("rte-appearance")]
        public EditorAppearance? Appearance { get; set; }

        [HtmlAttributeName("rte-density")]
        public EditorDensity? Density { get; set; }

        [HtmlAttributeName("rte-preset")]
        public ToolbarPreset? Preset { get; set; }

        [HtmlAttributeName("rte-mention-url")]
        public string? MentionUrl { get; set; }

        [HtmlAttributeName("rte-ai-url")]
        public string? AiUrl { get; set; }

        [HtmlAttributeName("rte-collab-url")]
        public string? CollabUrl { get; set; }

        [HtmlAttributeName("rte-rtl")]
        public bool? DirectionRtl { get; set; }

        [HtmlAttributeName("rte-radius")]
        public string? BorderRadius { get; set; }

        //  Miscellaneous 

        /// <summary>
        /// BCP-47 locale code for future localisation support. Default: <c>"en"</c>.
        /// </summary>
        [HtmlAttributeName("rte-locale")]
        public string? Locale { get; set; }

        //  Infrastructure 

        /// <summary>
        /// The current view context — injected by the Razor runtime.
        /// Not settable from markup.
        /// </summary>
        [ViewContext]
        [HtmlAttributeNotBound]
        public ViewContext ViewContext { get; set; } = default!;

        //  Constructor 

        /// <summary>
        /// Creates a new instance of <see cref="RichTextEditorTagHelper"/>.
        /// Dependencies are injected by the ASP.NET Core DI container.
        /// </summary>
        /// <param name="renderService">The service that builds the editor HTML/JS.</param>
        /// <param name="globalOptions">Application-wide default settings.</param>
        public RichTextEditorTagHelper(
            IEditorRenderService renderService,
            IOptions<RichTextGlobalOptions> globalOptions)
        {
            _renderService = renderService;
            _globalOptions = globalOptions.Value;
        }

        //  TagHelper lifecycle 

        /// <inheritdoc />
        /// <remarks>
        /// The entire <c>&lt;rich-text-editor&gt;</c> element is replaced by the rendered
        /// editor markup. No wrapping element is emitted.
        /// </remarks>
        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            // Build the merged options (tag attributes override global defaults)
            var options = BuildOptions();

            // Render full editor HTML
            var html = _renderService.Render(options, ViewContext);

            // Replace the <rich-text-editor> element entirely with the rendered HTML
            output.TagName = null;          // remove the element tag
            output.SuppressOutput();        // suppress default output
            output.PostElement.AppendHtml(html);  // inject rendered markup after the (now empty) element
        }

        //  Private helpers 

        /// <summary>
        /// Merges TagHelper attribute values with global defaults into a single
        /// <see cref="RichTextEditorOptions"/> instance passed to the render service.
        /// </summary>
        private RichTextEditorOptions BuildOptions()
        {
            // Derive the logical name and initial value from the model expression when available
            var logicalName = For?.Name
                ?? EditorId
                ?? $"rte_{Guid.NewGuid():N}";

            // ToString() handles any object model value; For?.Model is object? typed
            var initialValue = For?.Model?.ToString();

            // Build a clean HTML-id-safe identifier from the logical name
            var safeId = EditorId ?? $"rte_{SanitizeForId(logicalName)}";

            return new RichTextEditorOptions
            {
                // Identity
                Id = safeId,
                Name = logicalName,
                Value = initialValue,

                // Appearance — attribute value wins; fall back to global default
                Placeholder = Placeholder ?? _globalOptions.DefaultPlaceholder,
                Height = Height ?? _globalOptions.DefaultHeight,
                MinHeight = MinHeight ?? 120,
                MaxHeight = MaxHeight ?? 0,
                Theme = Theme ?? _globalOptions.DefaultTheme,
                ToolbarStyle = ToolbarStyle ?? _globalOptions.DefaultToolbarStyle,
                ToolbarGroups = ToolbarGroups ?? _globalOptions.DefaultToolbarGroups,
                CssClass = CssClass,

                // Behaviour
                OutputFormat = OutputFormat ?? _globalOptions.DefaultOutputFormat,
                ReadOnly = ReadOnly ?? false,
                SpellCheck = SpellCheck ?? true,

                // Validation
                Required = Required ?? false,

                // Image upload
                AllowImageUpload = AllowImageUpload ?? false,
                ImageUploadUrl = ImageUploadUrl,

                // Auto-save
                AutoSave = AutoSave ?? false,
                AutoSaveIntervalMs = AutoSaveIntervalMs ?? 30_000,

                // Callbacks
                OnChangeCallback = OnChangeCallback,
                OnReadyCallback = OnReadyCallback,
                StickyToolbar = StickyToolbar ?? true,
                ShowStatusBar = ShowStatusBar ?? true,
                Appearance = Appearance ?? _globalOptions.DefaultAppearance,
                Density = Density ?? _globalOptions.DefaultDensity,
                Preset = Preset ?? _globalOptions.DefaultPreset,
                FollowColorScheme = _globalOptions.FollowColorScheme,
                EnabledModules = _globalOptions.EnabledModules,
                MentionUrl = MentionUrl,
                AiUrl = AiUrl,
                CollabUrl = CollabUrl,
                DirectionRtl = DirectionRtl ?? (Locale?.StartsWith("ar", StringComparison.OrdinalIgnoreCase) == true
                    || Locale?.StartsWith("he", StringComparison.OrdinalIgnoreCase) == true),
                BorderRadius = BorderRadius,
                MarkdownShortcuts = _globalOptions.MarkdownShortcuts,
                SlashMenu = true,
                ImageResize = true,

                // Misc
                Locale = Locale ?? "en",
            };
        }

        /// <summary>
        /// Replaces any character that is not a letter, digit, or underscore with
        /// an underscore, producing a value that is safe for use as an HTML <c>id</c>.
        /// </summary>
        /// <param name="name">Raw name string (e.g. <c>"Post.Body"</c>).</param>
        /// <returns>Sanitised id string (e.g. <c>"Post_Body"</c>).</returns>
        private static string SanitizeForId(string name)
            => InvalidIdCharsRegex.Replace(name, "_");
    }
}
