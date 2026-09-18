namespace RazorRichText.Models
{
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
        None,

        /// <summary>Slash command menu plus a compact selection bubble. Default modern chrome.</summary>
        Slash
    }

}
