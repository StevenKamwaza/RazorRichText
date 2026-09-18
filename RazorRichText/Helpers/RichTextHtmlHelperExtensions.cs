using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;
using RazorRichText.Models;
using RazorRichText.Services;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace RazorRichText.Helpers
{
    /// <summary>
    /// Extension methods on <see cref="IHtmlHelper"/> and <see cref="IHtmlHelper{TModel}"/>
    /// for embedding rich text editor instances and page assets in Razor views.
    /// </summary>
    /// <remarks>
    /// These helpers are an alternative to the <c>&lt;rich-text-editor&gt;</c> TagHelper.
    /// Both produce identical output; prefer the TagHelper in views where you already have
    /// a strongly-typed model, and prefer these helpers when you need more programmatic
    /// control or want to reuse the same options object across multiple editors.
    /// </remarks>
    public static class RichTextHtmlHelperExtensions
    {
        // Shared compiled regex — same logic as in the TagHelper
        private static readonly Regex InvalidIdCharsRegex =
            new(@"[^a-zA-Z0-9_]", RegexOptions.Compiled);

        //  Editor rendering 

        /// <summary>
        /// Renders a rich text editor using a fluent options-builder callback.
        /// Use this overload when you do not have a strongly-typed model expression,
        /// or when you want full programmatic control over every option.
        /// </summary>
        /// <param name="html">The <see cref="IHtmlHelper"/> instance (injected by Razor).</param>
        /// <param name="configure">
        /// Callback that receives a <see cref="RichTextEditorOptions"/> object to configure.
        /// At minimum you should set <see cref="RichTextEditorOptions.Name"/>.
        /// </param>
        /// <returns><see cref="IHtmlContent"/> containing the complete editor markup.</returns>
        /// <example>
        /// <code>
        /// @Html.RichTextEditor(opts => {
        ///     opts.Name   = "Description";
        ///     opts.Value  = Model.Description;
        ///     opts.Height = 400;
        ///     opts.Theme  = RichTextTheme.Dark;
        ///     opts.ToolbarGroups = ToolbarGroups.TextFormatting | ToolbarGroups.Lists;
        /// })
        /// </code>
        /// </example>
        public static IHtmlContent RichTextEditor(
            this IHtmlHelper html,
            Action<RichTextEditorOptions> configure)
        {
            ArgumentNullException.ThrowIfNull(html);
            ArgumentNullException.ThrowIfNull(configure);

            // Start with default options and let the caller override them
            var opts = new RichTextEditorOptions();
            configure(opts);

            // Ensure an id is always set — derive from Name when not supplied
            if (string.IsNullOrWhiteSpace(opts.Id))
            {
                opts.Id = string.IsNullOrWhiteSpace(opts.Name)
                    ? $"rte_{Guid.NewGuid():N}"
                    : $"rte_{SanitizeForId(opts.Name)}";
            }

            var renderService = ResolveRenderService(html);
            return new HtmlString(renderService.Render(opts, html.ViewContext));
        }

        /// <summary>
        /// Renders a rich text editor bound to a model property via a strongly-typed
        /// lambda expression. The editor's <c>name</c> and initial <c>value</c> are
        /// derived automatically from the model metadata.
        /// </summary>
        /// <typeparam name="TModel">The view model type.</typeparam>
        /// <typeparam name="TProperty">
        /// The property type — must be <see langword="string"/> for rich text.
        /// </typeparam>
        /// <param name="html">The <see cref="IHtmlHelper{TModel}"/> instance.</param>
        /// <param name="expression">
        /// Lambda expression selecting the model property, e.g. <c>m => m.Body</c>.
        /// </param>
        /// <param name="configure">
        /// Optional callback to override default options (height, theme, toolbar groups, etc.).
        /// </param>
        /// <returns><see cref="IHtmlContent"/> containing the complete editor markup.</returns>
        /// <example>
        /// <code>
        /// &#64;* Minimal — uses global defaults *@
        /// @Html.RichTextEditorFor(m => m.Body)
        ///
        /// &#64;* With overrides *@
        /// @Html.RichTextEditorFor(m => m.Body, opts => {
        ///     opts.Height = 500;
        ///     opts.Theme  = RichTextTheme.Dark;
        ///     opts.ToolbarGroups = ToolbarGroups.All;
        ///     opts.AllowImageUpload = true;
        ///     opts.ImageUploadUrl   = "/api/images/upload";
        /// })
        /// </code>
        /// </example>
        public static IHtmlContent RichTextEditorFor<TModel, TProperty>(
            this IHtmlHelper<TModel> html,
            System.Linq.Expressions.Expression<Func<TModel, TProperty>> expression,
            Action<RichTextEditorOptions>? configure = null)
        {
            ArgumentNullException.ThrowIfNull(html);
            ArgumentNullException.ThrowIfNull(expression);

            // Resolve the model expression to get the property name and current value
            var expressionProvider = html.ViewContext.HttpContext.RequestServices
                .GetRequiredService<ModelExpressionProvider>();

            var modelExpression = expressionProvider.CreateModelExpression(
                html.ViewData, expression);

            // Initialise options from the model expression
            var opts = new RichTextEditorOptions
            {
                Id = $"rte_{SanitizeForId(modelExpression.Name)}",
                Name = modelExpression.Name,
                Value = modelExpression.Model as string
            };

            // Allow the caller to override anything
            configure?.Invoke(opts);

            // Ensure Id is always set even if configure() cleared it
            if (string.IsNullOrWhiteSpace(opts.Id))
                opts.Id = $"rte_{SanitizeForId(modelExpression.Name)}";

            var renderService = ResolveRenderService(html);
            return new HtmlString(renderService.Render(opts, html.ViewContext));
        }

        //  Read-only content display 

        /// <summary>
        /// Renders a read-only <c>&lt;div&gt;</c> containing sanitised rich text HTML.
        /// No editor, toolbar, or JavaScript is emitted — this is a simple display helper.
        /// </summary>
        /// <param name="html">The <see cref="IHtmlHelper"/> instance.</param>
        /// <param name="htmlContent">
        /// The HTML string to display. Should already be sanitised (e.g. the value
        /// retrieved from your database after running it through
        /// <see cref="Sanitizers.IHtmlSanitizerService.Sanitize(string?)"/>).
        /// </param>
        /// <param name="cssClass">
        /// Optional additional CSS class names added to the wrapper <c>&lt;div&gt;</c>.
        /// </param>
        /// <returns>
        /// <see cref="IHtmlContent"/> wrapping the HTML in a <c>&lt;div class="rte-display …"&gt;</c>.
        /// </returns>
        /// <example>
        /// <code>
        /// @Html.RichTextDisplay(Model.Body)
        /// @Html.RichTextDisplay(Model.Body, cssClass: "article-body prose")
        /// </code>
        /// </example>
        public static IHtmlContent RichTextDisplay(
            this IHtmlHelper html,
            string? htmlContent,
            string? cssClass = null,
            bool showToc = false,
            bool printFriendly = false)
        {
            ArgumentNullException.ThrowIfNull(html);
            var content = htmlContent ?? string.Empty;
            var cls = string.IsNullOrWhiteSpace(cssClass)
                ? "rte-display"
                : $"rte-display {cssClass.Trim()}";
            if (printFriendly) cls += " rte-display-print";

            if (!showToc)
                return new HtmlString($"""<div class="{cls}">{content}</div>""");

            var toc = BuildToc(content);
            return new HtmlString($"""<nav class="rte-toc" aria-label="Contents">{toc}</nav><div class="{cls}">{content}</div>""");
        }

        private static string BuildToc(string html)
        {
            var doc = new HtmlAgilityPack.HtmlDocument();
            doc.LoadHtml(html);
            var headings = doc.DocumentNode.SelectNodes("//h1|//h2|//h3|//h4");
            if (headings is null) return "";
            var sb = new StringBuilder();
            sb.Append("<ol>");
            foreach (var h in headings)
            {
                var text = HtmlAgilityPack.HtmlEntity.DeEntitize(h.InnerText);
                sb.Append("<li>").Append(System.Net.WebUtility.HtmlEncode(text)).Append("</li>");
            }
            sb.Append("</ol>");
            return sb.ToString();
        }

        //  Page asset rendering 

        /// <summary>
        /// Renders the Quill CSS <c>&lt;link&gt;</c> and JS <c>&lt;script&gt;</c> tags
        /// required by the rich text editor.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Call this helper <strong>once</strong> in your shared layout, inside
        /// <c>&lt;head&gt;</c> or just before <c>&lt;/body&gt;</c>. Placing it in the
        /// layout ensures Quill is available regardless of which page contains an editor.
        /// </para>
        /// <para>
        /// When <see cref="RichTextGlobalOptions.AutoIncludeScripts"/> is <c>true</c>
        /// (the default), assets are also injected automatically per-editor, so calling
        /// this helper in the layout is optional but recommended to avoid duplicate loads.
        /// Set <see cref="RichTextGlobalOptions.AutoIncludeScripts"/> to <c>false</c>
        /// and call this helper once to get the cleanest output.
        /// </para>
        /// </remarks>
        /// <param name="html">The <see cref="IHtmlHelper"/> instance.</param>
        /// <param name="theme">
        /// Editor theme — controls which Quill CSS variant is loaded.
        /// Must match the theme used by editors on the page.
        /// Defaults to <see cref="RichTextTheme.Light"/>.
        /// </param>
        /// <param name="toolbarStyle">
        /// Toolbar style — controls whether Snow or Bubble CSS is loaded.
        /// Defaults to <see cref="ToolbarStyle.Standard"/>.
        /// </param>
        /// <returns><see cref="IHtmlContent"/> containing the <c>&lt;link&gt;</c> and <c>&lt;script&gt;</c> tags.</returns>
        /// <example>
        /// <code>
        /// &lt;!-- In _Layout.cshtml, inside &lt;head&gt; --&gt;
        /// @Html.RenderRichTextAssets()
        ///
        /// &lt;!-- Dark theme variant --&gt;
        /// @Html.RenderRichTextAssets(theme: RichTextTheme.Dark)
        /// </code>
        /// </example>
        public static IHtmlContent RenderRichTextAssets(
            this IHtmlHelper html,
            RichTextTheme theme = RichTextTheme.Light,
            ToolbarStyle toolbarStyle = ToolbarStyle.Standard)
        {
            ArgumentNullException.ThrowIfNull(html);

            var renderService = ResolveRenderService(html);
            return new HtmlString(renderService.RenderPageAssets(theme, toolbarStyle));
        }

        //  Private helpers 

        /// <summary>
        /// Resolves the <see cref="IEditorRenderService"/> from the request's DI container.
        /// Throws a clear exception if the service is not registered (i.e.
        /// <c>AddRazorRichText()</c> was not called in <c>Program.cs</c>).
        /// </summary>
        private static IEditorRenderService ResolveRenderService(IHtmlHelper html)
        {
            var service = html.ViewContext.HttpContext.RequestServices
                .GetService<IEditorRenderService>();

            if (service is null)
                throw new InvalidOperationException(
                    "[RazorRichText] IEditorRenderService is not registered. " +
                    "Call builder.Services.AddRazorRichText() in Program.cs before using " +
                    "the RichTextEditor helpers or TagHelpers.");

            return service;
        }

        /// <summary>
        /// Replaces characters that are invalid in an HTML <c>id</c> attribute with underscores.
        /// For example: <c>"Post.Body"</c> → <c>"Post_Body"</c>.
        /// </summary>
        private static string SanitizeForId(string name)
            => InvalidIdCharsRegex.Replace(name, "_");
    }

}
