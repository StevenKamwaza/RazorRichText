namespace RazorRichText.Models
{
    /// <summary>
    /// All configuration options for a single rich text editor instance.
    /// Passed to both the TagHelper and the HtmlHelper overloads.
    /// Properties that are <c>null</c> (or 0 for integers) fall back to the
    /// values in <see cref="Configuration.RichTextGlobalOptions"/> that was
    /// registered via <c>AddRazorRichText()</c>.
    /// </summary>
    public sealed class RichTextEditorOptions
    {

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

        //  Initial content 

        /// <summary>
        /// Initial HTML content pre-loaded into the editor on page load.
        /// When binding with <c>asp-for</c> this is set automatically from
        /// the model value.
        /// </summary>
        public string? Value { get; set; }

        //  Appearance 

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

        //  Behaviour 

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

        //  Validation 

        /// <summary>
        /// Adds the HTML <c>required</c> attribute to the hidden input so that
        /// HTML5 client-side validation blocks empty submissions.
        /// Pair with <see cref="RichTextValidationAttributes.RequiredRichTextAttribute"/> on
        /// the model property for server-side validation.
        /// </summary>
        public bool Required { get; set; } = false;

        //  Image upload 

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

        //  Auto-save 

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

        //  JavaScript callbacks 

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

        /// <summary>When true, the toolbar stays visible while the editor surface scrolls.</summary>
        public bool StickyToolbar { get; set; } = true;

        /// <summary>Shows a status bar with word count, characters, and reading time.</summary>
        public bool ShowStatusBar { get; set; } = true;

        public EditorAppearance Appearance { get; set; } = EditorAppearance.Themed;

        public EditorDensity Density { get; set; } = EditorDensity.Comfortable;

        public ToolbarPreset Preset { get; set; } = ToolbarPreset.Blog;

        public bool FollowColorScheme { get; set; } = true;

        public string? BorderRadius { get; set; }

        public EditorModules EnabledModules { get; set; } = EditorModules.Tables | EditorModules.Mentions | EditorModules.Snippets;

        public IDictionary<string, string>? CssVariableOverrides { get; set; }

        public string? MentionUrl { get; set; }

        public string? AiUrl { get; set; }

        public string? CollabUrl { get; set; }

        public SanitizeProfile SanitizeProfile { get; set; } = SanitizeProfile.Default;

        public bool MarkdownShortcuts { get; set; } = true;

        public bool SlashMenu { get; set; } = true;

        public bool ImageResize { get; set; } = true;

        public bool DirectionRtl { get; set; } = false;

        //  Sanitization overrides 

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

        //  Misc 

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

}
