// ============================================================
//  RazorRichText — Services/QuillEditorRenderService.cs
//  Generates the complete HTML + CSS + JavaScript markup for
//  a Quill.js-backed rich text editor instance.
//
//  This is the core rendering engine. It is called by both
//  RichTextEditorTagHelper and RichTextHtmlHelperExtensions.
// ============================================================

using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Options;
using RazorRichText.Configuration;
using RazorRichText.Models;

namespace RazorRichText.Services
{

    /// <summary>
    /// Default implementation of <see cref="IEditorRenderService"/> using Quill.js 1.x.
    /// Registered as a Singleton — holds no mutable per-request state.
    /// </summary>
    public sealed class QuillEditorRenderService : IEditorRenderService
    {
        private readonly RichTextGlobalOptions _options;

        /// <summary>Constructor — options injected via IOptions pattern.</summary>
        public QuillEditorRenderService(IOptions<RichTextGlobalOptions> options)
        {
            _options = options.Value;
        }

        //  Public: Render 

        /// <inheritdoc />
        public string Render(RichTextEditorOptions opts, ViewContext viewContext)
        {
            // Derive stable, unique element IDs from the editor's logical name
            var wrapperId = opts.Id + "_wrapper";
            var editorDivId = opts.Id + "_editor";
            var inputId = opts.Id + "_input";

            var sb = new StringBuilder();

            // 1. Outer wrapper div
            var themeClass = ThemeCssClass(opts.Theme);
            var wrapperClass = ("rte-wrapper " + themeClass + " " + (opts.CssClass ?? "")).Trim();
            sb.AppendLine("<div id=\"" + wrapperId + "\" class=\"" + wrapperClass + "\" data-rte-id=\"" + opts.Id + "\">");

            // 2. Toolbar (Standard only, not in read-only mode)
            if (opts.ToolbarStyle == ToolbarStyle.Standard && !opts.ReadOnly)
                sb.AppendLine(BuildToolbar(opts));

            // 3. Editor surface div
            sb.AppendLine(BuildEditorSurface(opts, editorDivId));

            // 4. Hidden input (form submission target — model binder reads this)
            sb.AppendLine(BuildHiddenInput(opts, inputId));

            // 5. Character counter (only when a global max length is set)
            if (_options.MaxContentLength > 0)
                sb.AppendLine(BuildCharCounter(opts));

            // 6. Close wrapper
            sb.AppendLine("</div>");

            // 7. CDN assets (only when AutoIncludeScripts = true)
            if (_options.AutoIncludeScripts)
                sb.AppendLine(RenderPageAssets(opts.Theme, opts.ToolbarStyle));

            // 8. Quill initialisation script
            sb.AppendLine(BuildInitScript(opts, editorDivId, inputId, wrapperId));

            return sb.ToString();
        }

        /// <inheritdoc />
        public string RenderPageAssets(
            RichTextTheme theme = RichTextTheme.Light,
            ToolbarStyle toolbarStyle = ToolbarStyle.Standard)
        {
            var nonce = _options.CspNonce != null
                ? " nonce=\"" + HtmlEncoder.Default.Encode(_options.CspNonce) + "\""
                : string.Empty;

            var sb = new StringBuilder();

            // Quill CSS — snow for Standard toolbar, bubble for Bubble toolbar
            var quillCssUrl = toolbarStyle == ToolbarStyle.Bubble
                ? _options.QuillBubbleCssCdnUrl
                : _options.QuillSnowCssCdnUrl;

            sb.AppendLine("<link rel=\"stylesheet\" href=\"" + quillCssUrl + "\" />");
            sb.AppendLine("<style" + nonce + ">" + BuildEditorCss() + "</style>");
            sb.AppendLine("<script" + nonce + " src=\"" + _options.QuillJsCdnUrl + "\"></script>");

            return sb.ToString();
        }

        //  Private: HTML builders 

        /// <summary>
        /// Builds the toolbar div containing Quill format buttons based on the
        /// <see cref="RichTextEditorOptions.ToolbarGroups"/> flags.
        /// </summary>
        private static string BuildToolbar(RichTextEditorOptions opts)
        {
            var sb = new StringBuilder();
            sb.AppendLine("<div id=\"" + opts.Id + "_toolbar\" class=\"rte-toolbar ql-toolbar ql-snow\">");

            var g = opts.ToolbarGroups;

            if (g.HasFlag(ToolbarGroups.HeadingStyles))
                sb.AppendLine("<span class=\"ql-formats\"><select class=\"ql-header\" title=\"Heading\"><option value=\"1\">Heading 1</option><option value=\"2\">Heading 2</option><option value=\"3\">Heading 3</option><option value=\"4\">Heading 4</option><option selected>Normal</option></select></span>");

            if (g.HasFlag(ToolbarGroups.TextFormatting))
                sb.AppendLine("<span class=\"ql-formats\"><button class=\"ql-bold\" title=\"Bold\"></button><button class=\"ql-italic\" title=\"Italic\"></button><button class=\"ql-underline\" title=\"Underline\"></button><button class=\"ql-strike\" title=\"Strikethrough\"></button></span>");

            if (g.HasFlag(ToolbarGroups.Scripts))
                sb.AppendLine("<span class=\"ql-formats\"><button class=\"ql-script\" value=\"sub\" title=\"Subscript\"></button><button class=\"ql-script\" value=\"super\" title=\"Superscript\"></button></span>");

            if (g.HasFlag(ToolbarGroups.Colors))
                sb.AppendLine("<span class=\"ql-formats\"><select class=\"ql-color\" title=\"Text Color\"></select><select class=\"ql-background\" title=\"Highlight\"></select></span>");

            if (g.HasFlag(ToolbarGroups.Lists))
                sb.AppendLine("<span class=\"ql-formats\"><button class=\"ql-list\" value=\"ordered\" title=\"Numbered List\"></button><button class=\"ql-list\" value=\"bullet\" title=\"Bullet List\"></button><button class=\"ql-list\" value=\"check\" title=\"Task List\"></button><button class=\"ql-indent\" value=\"-1\" title=\"Decrease Indent\"></button><button class=\"ql-indent\" value=\"+1\" title=\"Increase Indent\"></button></span>");

            if (g.HasFlag(ToolbarGroups.Alignment))
                sb.AppendLine("<span class=\"ql-formats\"><select class=\"ql-align\" title=\"Alignment\"><option selected></option><option value=\"center\"></option><option value=\"right\"></option><option value=\"justify\"></option></select></span>");

            if (g.HasFlag(ToolbarGroups.Blockquote))
                sb.AppendLine("<span class=\"ql-formats\"><button class=\"ql-blockquote\" title=\"Blockquote\"></button></span>");

            if (g.HasFlag(ToolbarGroups.CodeBlocks))
                sb.AppendLine("<span class=\"ql-formats\"><button class=\"ql-code-block\" title=\"Code Block\"></button></span>");

            if (g.HasFlag(ToolbarGroups.Links))
                sb.AppendLine("<span class=\"ql-formats\"><button class=\"ql-link\" title=\"Insert Link\"></button></span>");

            if (g.HasFlag(ToolbarGroups.Images))
                sb.AppendLine("<span class=\"ql-formats\"><button class=\"ql-image\" title=\"Insert Image\"></button></span>");

            if (g.HasFlag(ToolbarGroups.HorizontalRule))
                sb.AppendLine("<span class=\"ql-formats\"><button class=\"ql-hr\" title=\"Horizontal Rule\"><svg viewBox=\"0 0 18 18\"><line class=\"ql-stroke\" x1=\"2\" x2=\"16\" y1=\"9\" y2=\"9\"/></svg></button></span>");

            if (g.HasFlag(ToolbarGroups.ClearFormat))
                sb.AppendLine("<span class=\"ql-formats\"><button class=\"ql-clean\" title=\"Clear Formatting\"></button></span>");

            if (g.HasFlag(ToolbarGroups.History))
            {
                sb.AppendLine("<span class=\"ql-formats\">");
                sb.AppendLine("<button class=\"ql-undo\" title=\"Undo\"><svg viewBox=\"0 0 18 18\"><polygon class=\"ql-fill ql-stroke\" points=\"6 10 4 12 2 10 6 10\"/><path class=\"ql-stroke\" d=\"M8.09,13.91A4.6,4.6,0,0,0,9,14,5,5,0,1,0,4,9\"/></svg></button>");
                sb.AppendLine("<button class=\"ql-redo\" title=\"Redo\"><svg viewBox=\"0 0 18 18\"><polygon class=\"ql-fill ql-stroke\" points=\"12 10 14 12 16 10 12 10\"/><path class=\"ql-stroke\" d=\"M9.91,13.91A4.6,4.6,0,0,1,9,14,5,5,0,1,1,14,9\"/></svg></button>");
                sb.AppendLine("</span>");
            }

            // Right-aligned controls
            bool hasRight = g.HasFlag(ToolbarGroups.WordCount)
                         || g.HasFlag(ToolbarGroups.SourceCode)
                         || g.HasFlag(ToolbarGroups.FullScreen);

            if (hasRight)
            {
                sb.AppendLine("<span class=\"ql-formats rte-toolbar-right\">");

                if (g.HasFlag(ToolbarGroups.WordCount))
                    sb.AppendLine("<span class=\"rte-word-count\" id=\"" + opts.Id + "_wordcount\" title=\"Word count\">0 words</span>");

                if (g.HasFlag(ToolbarGroups.SourceCode))
                    sb.AppendLine("<button class=\"ql-source-toggle\" title=\"Toggle HTML Source\"><svg viewBox=\"0 0 18 18\"><polyline class=\"ql-stroke\" points=\"5 7 1 11 5 15\"/><polyline class=\"ql-stroke\" points=\"13 7 17 11 13 15\"/><line class=\"ql-stroke\" x1=\"10\" x2=\"8\" y1=\"5\" y2=\"17\"/></svg></button>");

                if (g.HasFlag(ToolbarGroups.FullScreen))
                    sb.AppendLine("<button class=\"ql-fullscreen\" title=\"Toggle Fullscreen\"><svg viewBox=\"0 0 18 18\"><polyline class=\"ql-stroke\" points=\"1 6 1 1 6 1\"/><polyline class=\"ql-stroke\" points=\"17 6 17 1 12 1\"/><polyline class=\"ql-stroke\" points=\"1 12 1 17 6 17\"/><polyline class=\"ql-stroke\" points=\"17 12 17 17 12 17\"/></svg></button>");

                sb.AppendLine("</span>");
            }

            sb.AppendLine("</div>");
            return sb.ToString();
        }

        /// <summary>Builds the Quill editor surface div with inline height styles.</summary>
        private static string BuildEditorSurface(RichTextEditorOptions opts, string editorDivId)
        {
            var styles = new StringBuilder();
            if (opts.Height > 0) styles.Append("height:" + opts.Height + "px;");
            if (opts.MinHeight > 0) styles.Append("min-height:" + opts.MinHeight + "px;");
            if (opts.MaxHeight > 0) styles.Append("max-height:" + opts.MaxHeight + "px;overflow-y:auto;");

            var styleAttr = styles.Length > 0 ? " style=\"" + styles + "\"" : string.Empty;
            return "<div id=\"" + editorDivId + "\" class=\"rte-editor-surface\"" + styleAttr + "></div>";
        }

        /// <summary>
        /// Builds the hidden input that carries the editor's serialised value in
        /// the form POST. The model binder reads the <c>name</c> attribute to
        /// match it to the view-model property.
        /// </summary>
        private static string BuildHiddenInput(RichTextEditorOptions opts, string inputId)
        {
            var sb = new StringBuilder();
            var encodedValue = HtmlEncoder.Default.Encode(opts.Value ?? string.Empty);
            var encodedName = HtmlEncoder.Default.Encode(opts.Name ?? string.Empty);

            sb.Append("<input type=\"hidden\"");
            sb.Append(" id=\"" + inputId + "\"");
            sb.Append(" name=\"" + encodedName + "\"");
            sb.Append(" class=\"rte-hidden-input\"");
            sb.Append(" value=\"" + encodedValue + "\"");

            if (opts.Required)
                sb.Append(" required");

            if (opts.HtmlAttributes != null)
            {
                foreach (var kv in opts.HtmlAttributes)
                    sb.Append(" " + HtmlEncoder.Default.Encode(kv.Key) + "=\"" + HtmlEncoder.Default.Encode(kv.Value) + "\"");
            }

            sb.Append(" />");
            return sb.ToString();
        }

        /// <summary>Builds the character-counter bar shown below the editor.</summary>
        private string BuildCharCounter(RichTextEditorOptions opts)
        {
            return "<div class=\"rte-char-count\" id=\"" + opts.Id + "_charcount\">"
                 + "<span class=\"rte-current\">0</span> / " + _options.MaxContentLength.ToString("N0")
                 + "</div>";
        }

        //  Private: JavaScript init script 

        /// <summary>
        /// Builds the script block that creates and configures the Quill instance,
        /// wires all toolbar buttons, syncs content to the hidden input,
        /// handles image upload, sets up auto-save, and exposes the instance globally.
        /// </summary>
        private string BuildInitScript(
            RichTextEditorOptions opts,
            string editorDivId,
            string inputId,
            string wrapperId)
        {
            //  Serialise options as JS literals 
            var nonce = _options.CspNonce != null ? " nonce=\"" + HtmlEncoder.Default.Encode(_options.CspNonce) + "\"" : string.Empty;
            var quillTheme = opts.ToolbarStyle == ToolbarStyle.Bubble ? "bubble" : "snow";
            var toolbarCfg = opts.ToolbarStyle == ToolbarStyle.Standard && !opts.ReadOnly
                                   ? "\"#" + opts.Id + "_toolbar\""
                                   : opts.ToolbarStyle == ToolbarStyle.Bubble ? "true" : "false";
            var placeholder = JsStr(opts.Placeholder);
            var readOnly = opts.ReadOnly ? "true" : "false";
            var spellCheck = opts.SpellCheck ? "true" : "false";
            var outputFormat = opts.OutputFormat.ToString().ToLowerInvariant();
            var onChangeCb = opts.OnChangeCallback != null ? JsStr(opts.OnChangeCallback) : "null";
            var onReadyCb = opts.OnReadyCallback != null ? JsStr(opts.OnReadyCallback) : "null";
            var autoSave = opts.AutoSave ? "true" : "false";
            var autoSaveMs = opts.AutoSaveIntervalMs.ToString();
            var allowImages = opts.AllowImageUpload ? "true" : "false";
            var imageUploadUrl = opts.ImageUploadUrl != null ? JsStr(opts.ImageUploadUrl) : "null";
            var acceptTypes = JsStr(opts.AcceptedImageTypes);
            var maxImgBytes = opts.MaxImageSizeBytes.ToString();
            var maxLen = _options.MaxContentLength.ToString();
            var initialValue = JsStr(opts.Value ?? string.Empty);

            //  Build script using plain string concatenation 
            // (Raw string literals with {{ }} are avoided here to prevent the
            //  CS1012 / CS9006 compiler errors that affect older SDK versions.)
            var s = new StringBuilder();
            s.AppendLine("<script" + nonce + ">");
            s.AppendLine("(function () {");
            s.AppendLine("  'use strict';");
            s.AppendLine("");
            s.AppendLine("  /* Guard: Quill must be loaded before this script runs */");
            s.AppendLine("  if (typeof Quill === 'undefined') {");
            s.AppendLine("    console.error('[RazorRichText] Quill.js is not loaded. ' +");
            s.AppendLine("      'Call @Html.RenderRichTextAssets() in your layout <head>.');");
            s.AppendLine("    return;");
            s.AppendLine("  }");
            s.AppendLine("");
            s.AppendLine("  /*  Element IDs  */");
            s.AppendLine("  var wrapperId   = '" + wrapperId + "';");
            s.AppendLine("  var editorDivId = '" + editorDivId + "';");
            s.AppendLine("  var inputId     = '" + inputId + "';");
            s.AppendLine("  var editorId    = '" + opts.Id + "';");
            s.AppendLine("");
            s.AppendLine("  /*  Runtime config  */");
            s.AppendLine("  var outputFormat   = '" + outputFormat + "';");
            s.AppendLine("  var maxLen         = " + maxLen + ";");
            s.AppendLine("  var autoSave       = " + autoSave + ";");
            s.AppendLine("  var autoSaveMs     = " + autoSaveMs + ";");
            s.AppendLine("  var onChangeCb     = " + onChangeCb + ";");
            s.AppendLine("  var onReadyCb      = " + onReadyCb + ";");
            s.AppendLine("  var allowImages    = " + allowImages + ";");
            s.AppendLine("  var imageUploadUrl = " + imageUploadUrl + ";");
            s.AppendLine("  var acceptTypes    = " + acceptTypes + ";");
            s.AppendLine("  var maxImgBytes    = " + maxImgBytes + ";");
            s.AppendLine("  var initialValue   = " + initialValue + ";");
            s.AppendLine("");
            s.AppendLine("  /*  Create Quill instance  */");
            s.AppendLine("  var quill = new Quill('#' + editorDivId, {");
            s.AppendLine("    theme: '" + quillTheme + "',");
            s.AppendLine("    placeholder: " + placeholder + ",");
            s.AppendLine("    readOnly: " + readOnly + ",");
            s.AppendLine("    modules: {");
            s.AppendLine("      toolbar: " + toolbarCfg + ",");
            s.AppendLine("      history: { delay: 400, maxStack: 100, userOnly: true },");
            s.AppendLine("      clipboard: { matchVisual: false }");
            s.AppendLine("    }");
            s.AppendLine("  });");
            s.AppendLine("");
            s.AppendLine("  /*  Load initial content  */");
            s.AppendLine("  /* dangerouslyPasteHTML registers the delta correctly and         */");
            s.AppendLine("  /* triggers text-change so syncToInput fires immediately.         */");
            s.AppendLine("  if (initialValue) {");
            s.AppendLine("    quill.clipboard.dangerouslyPasteHTML(0, initialValue, 'silent');");
            s.AppendLine("  }");
            s.AppendLine("");
            s.AppendLine("  quill.root.setAttribute('spellcheck', " + spellCheck + ");");
            s.AppendLine("");
            s.AppendLine("  /*  syncToInput: write editor content to hidden <input>  */");
            s.AppendLine("  function syncToInput() {");
            s.AppendLine("    var inputEl = document.getElementById(inputId);");
            s.AppendLine("    if (!inputEl) return;");
            s.AppendLine("    var content;");
            s.AppendLine("    switch (outputFormat) {");
            s.AppendLine("      case 'html':");
            s.AppendLine("        /* Normalise Quill's empty-editor placeholder to '' */");
            s.AppendLine("        var raw = quill.root.innerHTML;");
            s.AppendLine("        content = (raw === '<p><br></p>' || raw === '<p></p>') ? '' : raw;");
            s.AppendLine("        break;");
            s.AppendLine("      case 'delta':");
            s.AppendLine("        content = JSON.stringify(quill.getContents());");
            s.AppendLine("        break;");
            s.AppendLine("      case 'plaintext':");
            s.AppendLine("        content = quill.getText().trimEnd();");
            s.AppendLine("        break;");
            s.AppendLine("      default:");
            s.AppendLine("        content = quill.root.innerHTML;");
            s.AppendLine("    }");
            s.AppendLine("    inputEl.value = content;");
            s.AppendLine("    updateCounters();");
            s.AppendLine("  }");
            s.AppendLine("");
            s.AppendLine("  /*  updateCounters: refresh char/word displays  */");
            s.AppendLine("  function updateCounters() {");
            s.AppendLine("    var text  = quill.getText();");
            s.AppendLine("    var chars = Math.max(0, text.length - 1);");
            s.AppendLine("    var words = text.trim() === '' ? 0");
            s.AppendLine("              : text.trim().split(/\\s+/).filter(Boolean).length;");
            s.AppendLine("");
            s.AppendLine("    var charEl = document.getElementById(editorId + '_charcount');");
            s.AppendLine("    if (charEl) {");
            s.AppendLine("      var cur = charEl.querySelector('.rte-current');");
            s.AppendLine("      if (cur) cur.textContent = chars;");
            s.AppendLine("      charEl.classList.toggle('rte-over-limit', maxLen > 0 && chars > maxLen);");
            s.AppendLine("    }");
            s.AppendLine("    var wdEl = document.getElementById(editorId + '_wordcount');");
            s.AppendLine("    if (wdEl) wdEl.textContent = words + (words === 1 ? ' word' : ' words');");
            s.AppendLine("  }");
            s.AppendLine("");
            s.AppendLine("  /*  Enforce max content length  */");
            s.AppendLine("  if (maxLen > 0) {");
            s.AppendLine("    quill.on('text-change', function (delta, old, source) {");
            s.AppendLine("      if (source !== 'user') return;");
            s.AppendLine("      var len = quill.getText().length - 1;");
            s.AppendLine("      if (len > maxLen) quill.deleteText(maxLen, len - maxLen, 'silent');");
            s.AppendLine("    });");
            s.AppendLine("  }");
            s.AppendLine("");
            s.AppendLine("  /*  Sync on every text-change  */");
            s.AppendLine("  quill.on('text-change', function () {");
            s.AppendLine("    syncToInput();");
            s.AppendLine("    if (onChangeCb && typeof window[onChangeCb] === 'function')");
            s.AppendLine("      window[onChangeCb](quill.root.innerHTML, quill, editorId);");
            s.AppendLine("  });");
            s.AppendLine("");
            s.AppendLine("  /*  Toolbar custom button wiring  */");
            s.AppendLine("  var toolbar = document.getElementById(editorId + '_toolbar');");
            s.AppendLine("  if (toolbar) {");
            s.AppendLine("    /* Undo */");
            s.AppendLine("    var undoBtn = toolbar.querySelector('.ql-undo');");
            s.AppendLine("    if (undoBtn) undoBtn.addEventListener('click', function () { quill.history.undo(); });");
            s.AppendLine("    /* Redo */");
            s.AppendLine("    var redoBtn = toolbar.querySelector('.ql-redo');");
            s.AppendLine("    if (redoBtn) redoBtn.addEventListener('click', function () { quill.history.redo(); });");
            s.AppendLine("");
            s.AppendLine("    /* Horizontal Rule */");
            s.AppendLine("    var hrBtn = toolbar.querySelector('.ql-hr');");
            s.AppendLine("    if (hrBtn) {");
            s.AppendLine("      hrBtn.addEventListener('click', function () {");
            s.AppendLine("        var range = quill.getSelection(true);");
            s.AppendLine("        if (range) {");
            s.AppendLine("          quill.insertText(range.index, '\\n', 'user');");
            s.AppendLine("          quill.insertEmbed(range.index + 1, 'divider', true, 'user');");
            s.AppendLine("          quill.setSelection(range.index + 2, 0, 'silent');");
            s.AppendLine("        }");
            s.AppendLine("      });");
            s.AppendLine("    }");
            s.AppendLine("");
            s.AppendLine("    /* Fullscreen */");
            s.AppendLine("    var fsBtn = toolbar.querySelector('.ql-fullscreen');");
            s.AppendLine("    if (fsBtn) {");
            s.AppendLine("      fsBtn.addEventListener('click', function () {");
            s.AppendLine("        var w = document.getElementById(wrapperId);");
            s.AppendLine("        var isFs = w.classList.toggle('rte-fullscreen');");
            s.AppendLine("        fsBtn.setAttribute('title', isFs ? 'Exit Fullscreen' : 'Toggle Fullscreen');");
            s.AppendLine("        quill.update();");
            s.AppendLine("      });");
            s.AppendLine("      document.addEventListener('keydown', function (e) {");
            s.AppendLine("        if (e.key === 'Escape') {");
            s.AppendLine("          var w = document.getElementById(wrapperId);");
            s.AppendLine("          if (w && w.classList.contains('rte-fullscreen')) {");
            s.AppendLine("            w.classList.remove('rte-fullscreen');");
            s.AppendLine("            fsBtn.setAttribute('title', 'Toggle Fullscreen');");
            s.AppendLine("            quill.update();");
            s.AppendLine("          }");
            s.AppendLine("        }");
            s.AppendLine("      });");
            s.AppendLine("    }");
            s.AppendLine("");
            s.AppendLine("    /* HTML Source toggle */");
            s.AppendLine("    var srcBtn = toolbar.querySelector('.ql-source-toggle');");
            s.AppendLine("    if (srcBtn) {");
            s.AppendLine("      srcBtn.addEventListener('click', function () {");
            s.AppendLine("        var sa = document.getElementById(editorId + '_source');");
            s.AppendLine("        if (!sa) {");
            s.AppendLine("          sa = document.createElement('textarea');");
            s.AppendLine("          sa.id = editorId + '_source';");
            s.AppendLine("          sa.className = 'rte-source-editor';");
            s.AppendLine("          sa.style.display = 'none';");
            s.AppendLine("          document.getElementById(editorDivId).insertAdjacentElement('afterend', sa);");
            s.AppendLine("        }");
            s.AppendLine("        var edDiv = document.getElementById(editorDivId);");
            s.AppendLine("        var showing = sa.style.display !== 'none';");
            s.AppendLine("        if (showing) {");
            s.AppendLine("          quill.root.innerHTML = sa.value;");
            s.AppendLine("          sa.style.display = 'none';");
            s.AppendLine("          edDiv.style.display = '';");
            s.AppendLine("          srcBtn.classList.remove('ql-active');");
            s.AppendLine("          syncToInput();");
            s.AppendLine("        } else {");
            s.AppendLine("          sa.value = quill.root.innerHTML;");
            s.AppendLine("          sa.style.display = 'block';");
            s.AppendLine("          edDiv.style.display = 'none';");
            s.AppendLine("          srcBtn.classList.add('ql-active');");
            s.AppendLine("        }");
            s.AppendLine("      });");
            s.AppendLine("    }");
            s.AppendLine("  } /* end toolbar wiring */");
            s.AppendLine("");
            s.AppendLine("  /*  Image upload  */");
            s.AppendLine("  if (allowImages && imageUploadUrl) {");
            s.AppendLine("    var tb = quill.getModule('toolbar');");
            s.AppendLine("    if (tb) {");
            s.AppendLine("      tb.addHandler('image', function () {");
            s.AppendLine("        var fi = document.createElement('input');");
            s.AppendLine("        fi.type = 'file';");
            s.AppendLine("        fi.accept = acceptTypes;");
            s.AppendLine("        fi.click();");
            s.AppendLine("        fi.onchange = function () {");
            s.AppendLine("          var file = fi.files && fi.files[0];");
            s.AppendLine("          if (!file) return;");
            s.AppendLine("          if (maxImgBytes > 0 && file.size > maxImgBytes) {");
            s.AppendLine("            alert('Image too large. Max: ' + (maxImgBytes / 1048576).toFixed(1) + ' MB');");
            s.AppendLine("            return;");
            s.AppendLine("          }");
            s.AppendLine("          var fd = new FormData();");
            s.AppendLine("          fd.append('file', file);");
            s.AppendLine("          fetch(imageUploadUrl, { method: 'POST', body: fd })");
            s.AppendLine("            .then(function (r) { return r.json(); })");
            s.AppendLine("            .then(function (d) {");
            s.AppendLine("              if (!d.url) throw new Error('No url in response');");
            s.AppendLine("              var range = quill.getSelection(true);");
            s.AppendLine("              quill.insertEmbed(range ? range.index : 0, 'image', d.url, 'user');");
            s.AppendLine("            })");
            s.AppendLine("            .catch(function (e) { console.error('[RazorRichText] Upload failed:', e); });");
            s.AppendLine("        };");
            s.AppendLine("      });");
            s.AppendLine("    }");
            s.AppendLine("  }");
            s.AppendLine("");
            s.AppendLine("  /*  Auto-save to localStorage  */");
            s.AppendLine("  if (autoSave) {");
            s.AppendLine("    var lsKey = 'rte_autosave_' + editorId;");
            s.AppendLine("    if (!initialValue) {");
            s.AppendLine("      try {");
            s.AppendLine("        var saved = localStorage.getItem(lsKey);");
            s.AppendLine("        if (saved) { quill.root.innerHTML = saved; syncToInput(); }");
            s.AppendLine("      } catch(e) {}");
            s.AppendLine("    }");
            s.AppendLine("    setInterval(function () {");
            s.AppendLine("      try { localStorage.setItem(lsKey, quill.root.innerHTML); } catch(e) {}");
            s.AppendLine("    }, autoSaveMs);");
            s.AppendLine("  }");
            s.AppendLine("");
            s.AppendLine("  /*  Expose Quill instance globally: window.__rte[editorId]  */");
            s.AppendLine("  window.__rte = window.__rte || {};");
            s.AppendLine("  window.__rte[editorId] = quill;");
            s.AppendLine("");
            s.AppendLine("  /*  Fire ready callback  */");
            s.AppendLine("  if (onReadyCb && typeof window[onReadyCb] === 'function')");
            s.AppendLine("    window[onReadyCb](quill, editorId);");
            s.AppendLine("");
            s.AppendLine("  /*  Initial sync  */");
            s.AppendLine("  /* Populates the hidden input immediately so a form submit that  */");
            s.AppendLine("  /* happens before any text-change still sends the loaded content. */");
            s.AppendLine("  syncToInput();");
            s.AppendLine("");
            s.AppendLine("  /*  Belt-and-braces: re-sync on form submit  */");
            s.AppendLine("  /* Guarantees the hidden input is current even in slow browsers. */");
            s.AppendLine("  (function () {");
            s.AppendLine("    var wrapper = document.getElementById(wrapperId);");
            s.AppendLine("    if (!wrapper) return;");
            s.AppendLine("    var form = wrapper.closest('form');");
            s.AppendLine("    if (!form) return;");
            s.AppendLine("    form.addEventListener('submit', function () { syncToInput(); }, { capture: true });");
            s.AppendLine("  })();");
            s.AppendLine("");
            s.AppendLine("})();");
            s.AppendLine("</script>");

            return s.ToString();
        }

        //  Private: CSS 

        /// <summary>
        /// Library CSS injected once per page.
        /// Uses CSS custom properties so host apps can override via their stylesheet.
        /// </summary>
        private static string BuildEditorCss()
        {
            return @"
/*  RazorRichText base styles  */
.rte-wrapper {
  --rte-bg:          #ffffff;
  --rte-border:      #d0d7de;
  --rte-toolbar-bg:  #f6f8fa;
  --rte-text:        #1f2328;
  --rte-placeholder: #9aa3ad;
  --rte-btn-hover:   #e8ecf0;
  --rte-focus-ring:  rgba(9,105,218,0.18);
  --rte-focus-border:#0969da;
  --rte-shadow:      0 1px 3px rgba(0,0,0,0.07);
  --rte-radius:      7px;
  --rte-font:        -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
  font-family:   var(--rte-font);
  border:        1px solid var(--rte-border);
  border-radius: var(--rte-radius);
  overflow:      hidden;
  background:    var(--rte-bg);
  color:         var(--rte-text);
  box-shadow:    var(--rte-shadow);
  transition:    border-color .2s ease, box-shadow .2s ease;
  position:      relative;
}
.rte-wrapper:focus-within {
  border-color: var(--rte-focus-border);
  box-shadow:   0 0 0 3px var(--rte-focus-ring);
}
.rte-toolbar {
  background:    var(--rte-toolbar-bg);
  border-bottom: 1px solid var(--rte-border);
  padding:       4px 8px;
  display:       flex;
  flex-wrap:     wrap;
  align-items:   center;
  gap:           2px;
  user-select:   none;
}
.rte-toolbar-right { margin-left: auto; display: flex; align-items: center; gap: 4px; }
.rte-toolbar .ql-formats button:hover,
.rte-toolbar .ql-formats button.ql-active { background: var(--rte-btn-hover); border-radius: 4px; }
.rte-word-count { font-size: 11px; color: var(--rte-placeholder); padding: 2px 6px; white-space: nowrap; }
.rte-editor-surface { background: var(--rte-bg); color: var(--rte-text); }
.rte-editor-surface .ql-editor {
  min-height:  inherit;
  font-family: var(--rte-font);
  font-size:   14px;
  line-height: 1.65;
  color:       var(--rte-text);
  padding:     14px 18px;
}
.rte-editor-surface .ql-editor.ql-blank::before { color: var(--rte-placeholder); font-style: normal; }
.rte-wrapper .ql-toolbar.ql-snow,
.rte-wrapper .ql-container.ql-snow,
.rte-wrapper .ql-container.ql-bubble { border: none; }
.rte-fullscreen {
  position: fixed !important; inset: 0 !important; z-index: 9999;
  border-radius: 0 !important; display: flex; flex-direction: column;
}
.rte-fullscreen .rte-editor-surface { flex: 1; overflow-y: auto; }
.rte-source-editor {
  display: block; width: 100%; padding: 14px 18px;
  font-family: 'Cascadia Code','Fira Code','Consolas','Courier New',monospace;
  font-size: 13px; line-height: 1.5; border: none; resize: vertical;
  min-height: 200px; background: var(--rte-bg); color: var(--rte-text); outline: none;
}
.rte-char-count {
  padding: 3px 12px; font-size: 11px; text-align: right;
  color: var(--rte-placeholder); background: var(--rte-toolbar-bg);
  border-top: 1px solid var(--rte-border);
}
.rte-char-count.rte-over-limit .rte-current { color: #cf222e; font-weight: 700; }

/*  Dark theme  */
.rte-theme-dark {
  --rte-bg:          #1e1e1e;  --rte-border:      #3a3a3a;
  --rte-toolbar-bg:  #252526;  --rte-text:        #d4d4d4;
  --rte-placeholder: #6b6b6b;  --rte-btn-hover:   #2d2d2d;
  --rte-focus-ring:  rgba(30,120,255,0.25);
  --rte-focus-border:#1e78ff;  --rte-shadow: 0 1px 4px rgba(0,0,0,0.5);
}
.rte-theme-dark .ql-snow .ql-stroke { stroke: #d4d4d4; }
.rte-theme-dark .ql-snow .ql-fill   { fill:   #d4d4d4; }
.rte-theme-dark .ql-snow .ql-picker-label { color: #d4d4d4; }
.rte-theme-dark .ql-snow .ql-picker-options { background: #252526; border: 1px solid #3a3a3a; }
.rte-theme-dark .ql-snow .ql-picker-item:hover { background: #2d2d2d; color: #d4d4d4; }

/*  High-contrast theme  */
.rte-theme-hc {
  --rte-bg: #000; --rte-border: #fff; --rte-toolbar-bg: #000;
  --rte-text: #fff; --rte-placeholder: #aaa; --rte-btn-hover: #333;
  --rte-focus-ring: rgba(255,255,0,0.4); --rte-focus-border: #ff0; --rte-shadow: none;
}
.rte-theme-hc .ql-snow .ql-stroke { stroke: #fff; }
.rte-theme-hc .ql-snow .ql-fill   { fill:   #fff; }
.rte-theme-hc .ql-snow .ql-picker-label { color: #fff; }
.rte-theme-hc .ql-snow .ql-picker-options { background: #000; border: 2px solid #fff; }
";
        }

        //  Private: utilities 

        /// <summary>CSS class name for the given theme.</summary>
        private static string ThemeCssClass(RichTextTheme theme) =>
            theme == RichTextTheme.Dark ? "rte-theme-dark" :
            theme == RichTextTheme.HighContrast ? "rte-theme-hc" : "rte-theme-light";

        /// <summary>
        /// Encodes a .NET string as a JavaScript single-quoted string literal.
        /// Escapes backslash, single-quote, newline, carriage-return, and
        /// the closing-script sequence to prevent injection.
        /// </summary>
        private static string JsStr(string value)
        {
            var escaped = value
                .Replace("\\", "\\\\")
                .Replace("'", "\\'")
                .Replace("\r", "\\r")
                .Replace("\n", "\\n")
                .Replace("</", "<\\/");
            return "'" + escaped + "'";
        }
    }
}