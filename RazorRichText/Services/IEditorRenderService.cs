// ============================================================
//  RazorRichText — Services/IEditorRenderService.cs
//  Generates the complete HTML + CSS + JavaScript markup for
//  a Quill.js-backed rich text editor instance.
//
//  This is the core rendering engine. It is called by both
//  RichTextEditorTagHelper and RichTextHtmlHelperExtensions.
// ============================================================

using Microsoft.AspNetCore.Mvc.Rendering;
using RazorRichText.Models;

namespace RazorRichText.Services
{
    /// <summary>
    /// Renders a complete rich text editor widget — HTML, CSS and JavaScript —
    /// for a single <see cref="RichTextEditorOptions"/> instance.
    /// </summary>
    public interface IEditorRenderService
    {
        /// <summary>Renders the full editor widget HTML for the given options.</summary>
        /// <param name="options">Per-instance editor configuration.</param>
        /// <param name="viewContext">Current view context.</param>
        string Render(RichTextEditorOptions options, ViewContext? viewContext = null);

        /// <summary>
        /// Renders the Quill CSS &lt;link&gt; and JS &lt;script&gt; asset tags.
        /// Call once in the shared layout &lt;head&gt;.
        /// </summary>
        string RenderPageAssets(
            RichTextTheme theme = RichTextTheme.Light,
            ToolbarStyle toolbarStyle = ToolbarStyle.Standard);
    }
}