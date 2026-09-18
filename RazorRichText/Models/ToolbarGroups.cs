namespace RazorRichText.Models
{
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

        /// <summary>Font size dropdown (12–32px).</summary>
        FontSize = 1 << 16,

        /// <summary>Font family dropdown (sans, serif, monospace).</summary>
        FontFamily = 1 << 17,

        /// <summary>Insert video URL embed (Quill video blot).</summary>
        Video = 1 << 18,

        /// <summary>Find / replace bar.</summary>
        FindReplace = 1 << 19,

        Tables = 1 << 20,

        Mentions = 1 << 21,

        /// <summary>
        /// Convenience constant that enables every available toolbar group.
        /// Equivalent to OR-ing every individual flag together.
        /// </summary>
        All = ~0
    }

}
