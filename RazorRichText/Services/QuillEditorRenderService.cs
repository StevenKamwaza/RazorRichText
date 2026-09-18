using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Options;
using RazorRichText.Assets;
using RazorRichText.Configuration;
using RazorRichText.Models;
using RazorRichText.Snippets;

namespace RazorRichText.Services
{
    /// <summary>
    /// Default implementation of <see cref="IEditorRenderService"/> using Quill.js 1.x.
    /// Shared CSS/JS is injected once per request; each editor only emits a compact mount call.
    /// </summary>
    public sealed class QuillEditorRenderService : IEditorRenderService
    {
        private const string AssetsInjectedKey = "__RazorRichText.AssetsInjected";
        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        private readonly RichTextGlobalOptions _options;
        private readonly IRichTextSnippetProvider _snippets;

        public QuillEditorRenderService(
            IOptions<RichTextGlobalOptions> options,
            IRichTextSnippetProvider snippets)
        {
            _options = options.Value;
            _snippets = snippets;
        }

        public string Render(RichTextEditorOptions opts, ViewContext? viewContext = null)
        {
            if (opts.Preset != ToolbarPreset.Custom)
                opts.ToolbarGroups = ToolbarPresetResolver.GroupsFor(opts.Preset);

            var wrapperId = opts.Id + "_wrapper";
            var editorDivId = opts.Id + "_editor";
            var inputId = opts.Id + "_input";

            var sb = new StringBuilder(2048);
            var themeClass = ThemeCssClass(opts.Theme);
            var extra = opts.CssClass ?? string.Empty;
            var sticky = opts.StickyToolbar ? " rte-sticky" : string.Empty;
            var appear = opts.Appearance == EditorAppearance.Ghost ? " rte-appear-ghost" :
                         opts.Appearance == EditorAppearance.Plain ? " rte-appear-plain" : " rte-appear-themed";
            var density = opts.Density == EditorDensity.Compact ? " rte-density-compact" : "";
            var follow = opts.FollowColorScheme ? " rte-follow" : "";
            var wrapperClass = ("rte-wrapper " + themeClass + sticky + appear + density + follow + " " + extra).Trim();

            var tokenStyle = BuildTokenStyle(opts);

            sb.Append("<div id=\"").Append(wrapperId)
              .Append("\" class=\"").Append(wrapperClass)
              .Append("\" data-rte-id=\"").Append(HtmlEncoder.Default.Encode(opts.Id ?? ""))
              .Append('"');
            if (tokenStyle.Length > 0) sb.Append(" style=\"").Append(tokenStyle).Append('"');
            sb.Append('>');

            if (!opts.ReadOnly && (opts.ToolbarStyle == ToolbarStyle.Standard || opts.Preset == ToolbarPreset.Full))
                sb.Append(BuildToolbar(opts));

            if (opts.ToolbarGroups.HasFlag(ToolbarGroups.FindReplace) && !opts.ReadOnly)
                sb.Append(BuildFindBar(opts));

            sb.Append(BuildEditorSurface(opts, editorDivId));
            sb.Append(BuildHiddenInput(opts, inputId));

            if (opts.ShowStatusBar && !opts.ReadOnly)
                sb.Append(BuildStatusBar(opts));
            else if (_options.MaxContentLength > 0)
                sb.Append(BuildCharCounter(opts));

            sb.Append("</div>");

            if (_options.AutoIncludeScripts)
                sb.Append(RenderPageAssetsOnce(viewContext, opts.Theme, opts.ToolbarStyle));

            sb.Append(BuildInitScript(opts, editorDivId, inputId, wrapperId));
            return sb.ToString();
        }

        public string RenderPageAssets(
            RichTextTheme theme = RichTextTheme.Light,
            ToolbarStyle toolbarStyle = ToolbarStyle.Standard)
            => BuildPageAssets(theme, toolbarStyle);

        private string RenderPageAssetsOnce(
            ViewContext? viewContext,
            RichTextTheme theme,
            ToolbarStyle toolbarStyle)
        {
            var items = viewContext?.HttpContext?.Items;
            if (items is not null)
            {
                if (items.ContainsKey(AssetsInjectedKey))
                    return string.Empty;
                items[AssetsInjectedKey] = true;
            }

            return BuildPageAssets(theme, toolbarStyle);
        }

        private string BuildPageAssets(RichTextTheme theme, ToolbarStyle toolbarStyle)
        {
            var nonce = NonceAttr();
            var sb = new StringBuilder();
            sb.Append("<link rel=\"stylesheet\" href=\"").Append(_options.QuillSnowCssCdnUrl).Append("\" />");
            if (toolbarStyle == ToolbarStyle.Bubble)
                sb.Append("<link rel=\"stylesheet\" href=\"").Append(_options.QuillBubbleCssCdnUrl).Append("\" />");

            if (_options.UseEmbeddedAssets)
            {
                var root = _options.EmbeddedAssetPath.TrimEnd('/');
                sb.Append("<link rel=\"stylesheet\" href=\"").Append(root).Append("/rte.css?v=")
                  .Append(EmbeddedAssetCatalog.CssHash).Append("\" />");
                sb.Append("<script").Append(nonce).Append(" src=\"").Append(_options.QuillJsCdnUrl).Append("\"></script>");
                sb.Append("<script").Append(nonce).Append(" src=\"").Append(root).Append("/rte.js?v=")
                  .Append(EmbeddedAssetCatalog.JsHash).Append("\"></script>");
            }
            else
            {
                sb.Append("<style").Append(nonce).Append('>').Append(EmbeddedAssetCatalog.Css.Value).Append("</style>");
                sb.Append("<script").Append(nonce).Append(" src=\"").Append(_options.QuillJsCdnUrl).Append("\"></script>");
                sb.Append("<script").Append(nonce).Append('>').Append(EmbeddedAssetCatalog.Js.Value).Append("</script>");
            }
            return sb.ToString();
        }

        private static string BuildToolbar(RichTextEditorOptions opts)
        {
            var sb = new StringBuilder();
            sb.Append("<div id=\"").Append(opts.Id)
              .Append("_toolbar\" class=\"rte-toolbar ql-toolbar ql-snow\" role=\"toolbar\" aria-label=\"Formatting\">");

            var g = opts.ToolbarGroups;

            if (g.HasFlag(ToolbarGroups.HeadingStyles))
                sb.Append("<span class=\"ql-formats\"><select class=\"ql-header\" title=\"Heading\"><option value=\"1\">Heading 1</option><option value=\"2\">Heading 2</option><option value=\"3\">Heading 3</option><option value=\"4\">Heading 4</option><option selected>Normal</option></select></span>");

            if (g.HasFlag(ToolbarGroups.FontFamily))
                sb.Append("<span class=\"ql-formats\"><select class=\"ql-font\" title=\"Font\"><option selected>Sans</option><option value=\"serif\">Serif</option><option value=\"monospace\">Mono</option></select></span>");

            if (g.HasFlag(ToolbarGroups.FontSize))
                sb.Append("<span class=\"ql-formats\"><select class=\"ql-size\" title=\"Size\"><option value=\"12px\">12</option><option value=\"14px\" selected>14</option><option value=\"16px\">16</option><option value=\"18px\">18</option><option value=\"24px\">24</option><option value=\"32px\">32</option></select></span>");

            if (g.HasFlag(ToolbarGroups.TextFormatting))
                sb.Append("<span class=\"ql-formats\"><button type=\"button\" class=\"ql-bold\" title=\"Bold (Ctrl+B)\"></button><button type=\"button\" class=\"ql-italic\" title=\"Italic (Ctrl+I)\"></button><button type=\"button\" class=\"ql-underline\" title=\"Underline (Ctrl+U)\"></button><button type=\"button\" class=\"ql-strike\" title=\"Strikethrough\"></button></span>");

            if (g.HasFlag(ToolbarGroups.Scripts))
                sb.Append("<span class=\"ql-formats\"><button type=\"button\" class=\"ql-script\" value=\"sub\" title=\"Subscript\"></button><button type=\"button\" class=\"ql-script\" value=\"super\" title=\"Superscript\"></button></span>");

            if (g.HasFlag(ToolbarGroups.Colors))
                sb.Append("<span class=\"ql-formats\"><select class=\"ql-color\" title=\"Text color\"></select><select class=\"ql-background\" title=\"Highlight\"></select></span>");

            if (g.HasFlag(ToolbarGroups.Lists))
                sb.Append("<span class=\"ql-formats\"><button type=\"button\" class=\"ql-list\" value=\"ordered\" title=\"Numbered list\"></button><button type=\"button\" class=\"ql-list\" value=\"bullet\" title=\"Bullet list\"></button><button type=\"button\" class=\"ql-list\" value=\"check\" title=\"Task list\"></button><button type=\"button\" class=\"ql-indent\" value=\"-1\" title=\"Decrease indent\"></button><button type=\"button\" class=\"ql-indent\" value=\"+1\" title=\"Increase indent\"></button></span>");

            if (g.HasFlag(ToolbarGroups.Alignment))
                sb.Append("<span class=\"ql-formats\"><select class=\"ql-align\" title=\"Alignment\"><option selected></option><option value=\"center\"></option><option value=\"right\"></option><option value=\"justify\"></option></select></span>");

            if (g.HasFlag(ToolbarGroups.Blockquote))
                sb.Append("<span class=\"ql-formats\"><button type=\"button\" class=\"ql-blockquote\" title=\"Blockquote\"></button></span>");

            if (g.HasFlag(ToolbarGroups.CodeBlocks))
                sb.Append("<span class=\"ql-formats\"><button type=\"button\" class=\"ql-code\" title=\"Inline code\"></button><button type=\"button\" class=\"ql-code-block\" title=\"Code block\"></button></span>");

            if (g.HasFlag(ToolbarGroups.Links))
                sb.Append("<span class=\"ql-formats\"><button type=\"button\" class=\"ql-link\" title=\"Insert link\"></button></span>");

            if (g.HasFlag(ToolbarGroups.Images))
                sb.Append("<span class=\"ql-formats\"><button type=\"button\" class=\"ql-image\" title=\"Insert image\"></button></span>");

            if (g.HasFlag(ToolbarGroups.Tables))
                sb.Append("<span class=\"ql-formats\"><button type=\"button\" class=\"ql-table-insert\" title=\"Insert table\">Tbl</button></span>");

            if (g.HasFlag(ToolbarGroups.Video))
                sb.Append("<span class=\"ql-formats\"><button type=\"button\" class=\"ql-video\" title=\"Insert video\"></button></span>");

            if (g.HasFlag(ToolbarGroups.HorizontalRule))
                sb.Append("<span class=\"ql-formats\"><button type=\"button\" class=\"ql-hr\" title=\"Horizontal rule\" aria-label=\"Horizontal rule\"><svg viewBox=\"0 0 18 18\"><line class=\"ql-stroke\" x1=\"2\" x2=\"16\" y1=\"9\" y2=\"9\"/></svg></button></span>");

            if (g.HasFlag(ToolbarGroups.ClearFormat))
                sb.Append("<span class=\"ql-formats\"><button type=\"button\" class=\"ql-clean\" title=\"Clear formatting\"></button></span>");

            if (g.HasFlag(ToolbarGroups.History))
            {
                sb.Append("<span class=\"ql-formats\">");
                sb.Append("<button type=\"button\" class=\"ql-undo\" title=\"Undo (Ctrl+Z)\" aria-label=\"Undo\"><svg viewBox=\"0 0 18 18\"><polygon class=\"ql-fill ql-stroke\" points=\"6 10 4 12 2 10 6 10\"/><path class=\"ql-stroke\" d=\"M8.09,13.91A4.6,4.6,0,0,0,9,14,5,5,0,1,0,4,9\"/></svg></button>");
                sb.Append("<button type=\"button\" class=\"ql-redo\" title=\"Redo (Ctrl+Y)\" aria-label=\"Redo\"><svg viewBox=\"0 0 18 18\"><polygon class=\"ql-fill ql-stroke\" points=\"12 10 14 12 16 10 12 10\"/><path class=\"ql-stroke\" d=\"M9.91,13.91A4.6,4.6,0,0,1,9,14,5,5,0,1,1,14,9\"/></svg></button>");
                sb.Append("</span>");
            }

            var hasRight = g.HasFlag(ToolbarGroups.WordCount)
                         || g.HasFlag(ToolbarGroups.SourceCode)
                         || g.HasFlag(ToolbarGroups.FullScreen)
                         || g.HasFlag(ToolbarGroups.FindReplace);

            if (hasRight)
            {
                sb.Append("<span class=\"ql-formats rte-toolbar-right\">");
                if (g.HasFlag(ToolbarGroups.WordCount))
                    sb.Append("<span class=\"rte-word-count\" id=\"").Append(opts.Id).Append("_wordcount\" title=\"Word count\">0 words</span>");
                if (g.HasFlag(ToolbarGroups.FindReplace))
                    sb.Append("<button type=\"button\" class=\"ql-find\" title=\"Find and replace\" aria-label=\"Find\">F</button>");
                if (g.HasFlag(ToolbarGroups.SourceCode))
                    sb.Append("<button type=\"button\" class=\"ql-source-toggle\" title=\"Toggle HTML source\" aria-label=\"HTML source\"><svg viewBox=\"0 0 18 18\"><polyline class=\"ql-stroke\" points=\"5 7 1 11 5 15\"/><polyline class=\"ql-stroke\" points=\"13 7 17 11 13 15\"/><line class=\"ql-stroke\" x1=\"10\" x2=\"8\" y1=\"5\" y2=\"17\"/></svg></button>");
                if (g.HasFlag(ToolbarGroups.FullScreen))
                    sb.Append("<button type=\"button\" class=\"ql-fullscreen\" title=\"Toggle fullscreen\" aria-pressed=\"false\"><svg viewBox=\"0 0 18 18\"><polyline class=\"ql-stroke\" points=\"1 6 1 1 6 1\"/><polyline class=\"ql-stroke\" points=\"17 6 17 1 12 1\"/><polyline class=\"ql-stroke\" points=\"1 12 1 17 6 17\"/><polyline class=\"ql-stroke\" points=\"17 12 17 17 12 17\"/></svg></button>");
                sb.Append("</span>");
            }

            sb.Append("</div>");
            return sb.ToString();
        }

        private static string BuildFindBar(RichTextEditorOptions opts) =>
            "<div class=\"rte-findbar\" id=\"" + opts.Id + "_findbar\" role=\"search\" hidden>" +
            "<input class=\"rte-find-q\" type=\"search\" placeholder=\"Find…\" aria-label=\"Find\" />" +
            "<input class=\"rte-find-r\" type=\"text\" placeholder=\"Replace…\" aria-label=\"Replace\" />" +
            "<button type=\"button\" class=\"rte-find-next\">Next</button>" +
            "<button type=\"button\" class=\"rte-find-replace\">Replace</button>" +
            "<button type=\"button\" class=\"rte-find-close\">Close</button></div>";

        private static string BuildEditorSurface(RichTextEditorOptions opts, string editorDivId)
        {
            var styles = new StringBuilder();
            if (opts.Height > 0) styles.Append("height:").Append(opts.Height).Append("px;");
            if (opts.MinHeight > 0) styles.Append("min-height:").Append(opts.MinHeight).Append("px;");
            if (opts.MaxHeight > 0) styles.Append("max-height:").Append(opts.MaxHeight).Append("px;overflow-y:auto;");
            var styleAttr = styles.Length > 0 ? " style=\"" + styles + "\"" : string.Empty;
            return "<div id=\"" + editorDivId + "\" class=\"rte-editor-surface\"" + styleAttr + "></div>";
        }

        private static string BuildHiddenInput(RichTextEditorOptions opts, string inputId)
        {
            var sb = new StringBuilder();
            var encodedValue = HtmlEncoder.Default.Encode(opts.Value ?? string.Empty);
            var encodedName = HtmlEncoder.Default.Encode(opts.Name ?? string.Empty);

            sb.Append("<input type=\"hidden\"");
            sb.Append(" id=\"").Append(inputId).Append('"');
            sb.Append(" name=\"").Append(encodedName).Append('"');
            sb.Append(" class=\"rte-hidden-input\"");
            sb.Append(" value=\"").Append(encodedValue).Append('"');
            if (opts.Required)
                sb.Append(" required data-val=\"true\" data-val-requiredrichtext=\"Required\"");
            if (opts.HtmlAttributes != null)
            {
                foreach (var kv in opts.HtmlAttributes)
                    sb.Append(' ').Append(HtmlEncoder.Default.Encode(kv.Key))
                      .Append("=\"").Append(HtmlEncoder.Default.Encode(kv.Value)).Append('"');
            }
            sb.Append(" />");
            return sb.ToString();
        }

        private string BuildCharCounter(RichTextEditorOptions opts) =>
            "<div class=\"rte-char-count\" id=\"" + opts.Id + "_charcount\">"
            + "<span class=\"rte-current\">0</span> / " + _options.MaxContentLength.ToString("N0")
            + "</div>";

        private string BuildStatusBar(RichTextEditorOptions opts)
        {
            var max = _options.MaxContentLength > 0
                ? " / " + _options.MaxContentLength.ToString("N0")
                : string.Empty;
            return "<div class=\"rte-status\" id=\"" + opts.Id + "_status\">"
                 + "<span><span id=\"" + opts.Id + "_st_words\">0 words</span>"
                 + " · <span id=\"" + opts.Id + "_st_chars\" class=\"rte-current\">0 chars</span>" + max
                 + " · <span id=\"" + opts.Id + "_st_read\">0 min read</span></span>"
                 + "<span class=\"rte-autosave-dot\" id=\"" + opts.Id + "_saved\" title=\"Draft saved\"></span>"
                 + "</div>";
        }

        private string BuildInitScript(
            RichTextEditorOptions opts,
            string editorDivId,
            string inputId,
            string wrapperId)
        {
            var useStandard = (opts.ToolbarStyle == ToolbarStyle.Standard || opts.Preset == ToolbarPreset.Full)
                              && opts.ToolbarStyle != ToolbarStyle.Slash
                              && opts.ToolbarStyle != ToolbarStyle.None
                              && !opts.ReadOnly;
            var toolbarCfg = useStandard
                ? "#" + opts.Id + "_toolbar"
                : opts.ToolbarStyle == ToolbarStyle.Bubble ? (object)true : false;

            var modulesUrl = _options.UseEmbeddedAssets
                ? _options.EmbeddedAssetPath.TrimEnd('/') + "/rte-modules.js?v=" + EmbeddedAssetCatalog.ModulesHash
                : null;

            var snippetPayload = (opts.EnabledModules & EditorModules.Snippets) != 0
                ? _snippets.GetSnippets().Select(s => new { s.Id, s.Label, s.Html, s.SlashTrigger }).ToList()
                : [];

            var payload = new
            {
                wrapperId,
                editorDivId,
                inputId,
                editorId = opts.Id,
                theme = opts.ToolbarStyle == ToolbarStyle.Bubble ? "bubble" : "snow",
                toolbar = toolbarCfg,
                placeholder = opts.Placeholder,
                readOnly = opts.ReadOnly,
                spellCheck = opts.SpellCheck,
                outputFormat = opts.OutputFormat.ToString().ToLowerInvariant(),
                onChange = opts.OnChangeCallback,
                onReady = opts.OnReadyCallback,
                autoSave = opts.AutoSave,
                autoSaveMs = opts.AutoSaveIntervalMs,
                allowImages = opts.AllowImageUpload,
                imageUploadUrl = opts.ImageUploadUrl,
                acceptTypes = opts.AcceptedImageTypes,
                maxImgBytes = opts.MaxImageSizeBytes,
                maxLen = _options.MaxContentLength,
                initialValue = opts.Value ?? string.Empty,
                cleanPaste = _options.CleanPasteFromWord,
                slash = opts.SlashMenu && opts.ToolbarStyle != ToolbarStyle.None,
                bubble = opts.ToolbarStyle is ToolbarStyle.Slash or ToolbarStyle.Bubble,
                markdown = opts.MarkdownShortcuts,
                imageResize = opts.ImageResize,
                dirRtl = opts.DirectionRtl,
                mentionUrl = opts.MentionUrl,
                aiUrl = opts.AiUrl,
                collabUrl = opts.CollabUrl,
                comments = (opts.EnabledModules & EditorModules.Comments) != 0,
                modules = (int)opts.EnabledModules,
                modulesUrl,
                snippets = snippetPayload
            };

            var json = JsonSerializer.Serialize(payload, JsonOpts);
            return "<script" + NonceAttr() + ">(function(){function go(n){if(window.RazorRichText){RazorRichText.mount(" + json + ");return;}if(n<80)setTimeout(function(){go(n+1);},50);}go(0);})();</script>";
        }

        private static string BuildTokenStyle(RichTextEditorOptions opts)
        {
            var sb = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(opts.BorderRadius))
                sb.Append("--rte-radius:").Append(HtmlEncoder.Default.Encode(opts.BorderRadius)).Append(';');
            if (opts.CssVariableOverrides != null)
            {
                foreach (var kv in opts.CssVariableOverrides)
                {
                    var key = kv.Key.StartsWith("--", StringComparison.Ordinal) ? kv.Key : "--" + kv.Key;
                    sb.Append(HtmlEncoder.Default.Encode(key)).Append(':')
                      .Append(HtmlEncoder.Default.Encode(kv.Value)).Append(';');
                }
            }
            return sb.ToString();
        }

        private string NonceAttr() =>
            _options.CspNonce != null
                ? " nonce=\"" + HtmlEncoder.Default.Encode(_options.CspNonce) + "\""
                : string.Empty;

        private static string ThemeCssClass(RichTextTheme theme) =>
            theme == RichTextTheme.Dark ? "rte-theme-dark" :
            theme == RichTextTheme.HighContrast ? "rte-theme-hc" : "rte-theme-light";
    }
}
