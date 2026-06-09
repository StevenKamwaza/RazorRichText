namespace RazorRichText.Models
{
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

}
