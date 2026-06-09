using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Options;
using RazorRichText.Configuration;
using RazorRichText.Models;

namespace RazorRichText.Services
{
    /// <summary>
    /// Renders a complete rich text editor widget (HTML markup, inline CSS, and
    /// JavaScript initialisation) for a single <see cref="RichTextEditorOptions"/> instance.
    /// </summary>
    public interface IEditorRenderService
    {
        /// <summary>
        /// Renders the full editor widget HTML for the given options.
        /// </summary>
        /// <param name="options">Per-instance editor configuration.</param>
        /// <param name="viewContext">The current <see cref="ViewContext"/> (used for anti-forgery and environment detection).</param>
        /// <returns>Raw HTML string ready to be written into the page via <c>@Html.Raw(…)</c>.</returns>
        string Render(RichTextEditorOptions options, ViewContext viewContext);

        /// <summary>
        /// Renders only the Quill CSS &lt;link&gt; and JS &lt;script&gt; asset tags.
        /// Call this once in the shared layout <c>&lt;head&gt;</c> or at the end of
        /// <c>&lt;body&gt;</c> when <see cref="RichTextGlobalOptions.AutoIncludeScripts"/>
        /// is <c>false</c>.
        /// </summary>
        /// <param name="theme">Editor theme — determines which Quill CSS variant to load.</param>
        /// <param name="toolbarStyle">Toolbar style — determines Snow vs Bubble CSS.</param>
        /// <returns>Raw HTML string containing &lt;link&gt; and &lt;script&gt; tags.</returns>
        string RenderPageAssets(
            RichTextTheme theme = RichTextTheme.Light,
            ToolbarStyle toolbarStyle = ToolbarStyle.Standard);
    }

    /// <summary>
    /// Default implementation of <see cref="IEditorRenderService"/> using Quill.js 1.x.
    /// </summary>
    /// <remarks>
    /// Registered as a singleton by
    /// <see cref="Extensions.ServiceCollectionExtensions.AddRazorRichText(Microsoft.Extensions.DependencyInjection.IServiceCollection)"/>
    /// because it holds no mutable per-request state.
    /// </remarks>
    public sealed class QuillEditorRenderService : IEditorRenderService
    {
        private readonly RichTextGlobalOptions _options;

        /// <summary>
        /// Initialises the render service with global options.
        /// </summary>
        public QuillEditorRenderService(IOptions<RichTextGlobalOptions> options)
        {
            _options = options.Value;
        }

        // ─── Public: Render ───────────────────────────────────────────────────────

        /// <inheritdoc />
        public string Render(RichTextEditorOptions opts, ViewContext viewContext)
        {
            // Derive stable element IDs from the editor's logical name
            var wrapperId = $"{opts.Id}_wrapper";
            var editorDivId = $"{opts.Id}_editor";
            var inputId = $"{opts.Id}_input";

            var sb = new StringBuilder();

            // 1. Outer wrapper <div> ─────────────────────────────────────────────
            var themeClass = ThemeCssClass(opts.Theme);
            var wrapperClass = $"rte-wrapper {themeClass} {opts.CssClass}".Trim();

            sb.AppendLine($"""<div id="{wrapperId}" class="{wrapperClass}" data-rte-id="{opts.Id}">""");

            // 2. Toolbar (Standard mode only) ────────────────────────────────────
            if (opts.ToolbarStyle == ToolbarStyle.Standard && !opts.ReadOnly)
                sb.AppendLine(BuildToolbar(opts));

            // 3. Editor surface <div> ────────────────────────────────────────────
            sb.AppendLine(BuildEditorSurface(opts, editorDivId));

            // 4. Hidden <input> (form submission target) ─────────────────────────
            sb.AppendLine(BuildHiddenInput(opts, inputId));

            // 5. Character counter (when a global max is configured) ──────────────
            if (_options.MaxContentLength > 0)
                sb.AppendLine(BuildCharCounter(opts));

            // 6. Close wrapper
            sb.AppendLine("</div>");

            // 7. Page assets (CSS + JS) — only if AutoIncludeScripts is on ────────
            if (_options.AutoIncludeScripts)
                sb.AppendLine(RenderPageAssets(opts.Theme, opts.ToolbarStyle));

            // 8. Initialisation script ────────────────────────────────────────────
            sb.AppendLine(BuildInitScript(opts, editorDivId, inputId, wrapperId));

            return sb.ToString();
        }

        /// <inheritdoc />
        public string RenderPageAssets(
            RichTextTheme theme = RichTextTheme.Light,
            ToolbarStyle toolbarStyle = ToolbarStyle.Standard)
        {
            var nonce = _options.CspNonce is not null
                ? $""" nonce="{HtmlEncoder.Default.Encode(_options.CspNonce)}" """
                : string.Empty;

            var sb = new StringBuilder();

            // Quill CSS — snow theme for Standard toolbar, bubble for Bubble toolbar
            var quillCssUrl = toolbarStyle == ToolbarStyle.Bubble
                ? _options.QuillBubbleCssCdnUrl
                : _options.QuillSnowCssCdnUrl;

            sb.AppendLine($"""<link rel="stylesheet" href="{quillCssUrl}" />""");

            // Library-specific CSS injected inline
            sb.AppendLine($"""<style{nonce}>{BuildEditorCss()}</style>""");

            // Quill JS
            sb.AppendLine($"""<script{nonce} src="{_options.QuillJsCdnUrl}"></script>""");

            return sb.ToString();
        }

        // ─── Private: HTML builders ───────────────────────────────────────────────

        /// <summary>
        /// Builds the toolbar <c>&lt;div&gt;</c> containing Quill format buttons
        /// based on the <see cref="RichTextEditorOptions.ToolbarGroups"/> flags.
        /// </summary>
        private static string BuildToolbar(RichTextEditorOptions opts)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"""<div id="{opts.Id}_toolbar" class="rte-toolbar ql-toolbar ql-snow">""");

            var groups = opts.ToolbarGroups;

            // Each group is only emitted when the corresponding flag is set.
            // Groups are wrapped in <span class="ql-formats"> which Quill uses for spacing.

            if (groups.HasFlag(ToolbarGroups.HeadingStyles))
            {
                sb.AppendLine("""
                <span class="ql-formats">
                  <select class="ql-header" title="Heading">
                    <option value="1">Heading 1</option>
                    <option value="2">Heading 2</option>
                    <option value="3">Heading 3</option>
                    <option value="4">Heading 4</option>
                    <option selected>Normal</option>
                  </select>
                </span>
                """);
            }

            if (groups.HasFlag(ToolbarGroups.TextFormatting))
            {
                sb.AppendLine("""
                <span class="ql-formats">
                  <button class="ql-bold"      title="Bold (Ctrl+B)"></button>
                  <button class="ql-italic"    title="Italic (Ctrl+I)"></button>
                  <button class="ql-underline" title="Underline (Ctrl+U)"></button>
                  <button class="ql-strike"    title="Strikethrough"></button>
                </span>
                """);
            }

            if (groups.HasFlag(ToolbarGroups.Scripts))
            {
                sb.AppendLine("""
                <span class="ql-formats">
                  <button class="ql-script" value="sub"   title="Subscript"></button>
                  <button class="ql-script" value="super" title="Superscript"></button>
                </span>
                """);
            }

            if (groups.HasFlag(ToolbarGroups.Colors))
            {
                sb.AppendLine("""
                <span class="ql-formats">
                  <select class="ql-color"      title="Text Color"></select>
                  <select class="ql-background" title="Highlight Color"></select>
                </span>
                """);
            }

            if (groups.HasFlag(ToolbarGroups.Lists))
            {
                sb.AppendLine("""
                <span class="ql-formats">
                  <button class="ql-list" value="ordered" title="Numbered List"></button>
                  <button class="ql-list" value="bullet"  title="Bullet List"></button>
                  <button class="ql-list" value="check"   title="Task List"></button>
                  <button class="ql-indent" value="-1"    title="Decrease Indent"></button>
                  <button class="ql-indent" value="+1"    title="Increase Indent"></button>
                </span>
                """);
            }

            if (groups.HasFlag(ToolbarGroups.Alignment))
            {
                sb.AppendLine("""
                <span class="ql-formats">
                  <select class="ql-align" title="Text Alignment">
                    <option selected title="Left"></option>
                    <option value="center"  title="Center"></option>
                    <option value="right"   title="Right"></option>
                    <option value="justify" title="Justify"></option>
                  </select>
                </span>
                """);
            }

            if (groups.HasFlag(ToolbarGroups.Blockquote))
            {
                sb.AppendLine("""
                <span class="ql-formats">
                  <button class="ql-blockquote" title="Blockquote"></button>
                </span>
                """);
            }

            if (groups.HasFlag(ToolbarGroups.CodeBlocks))
            {
                sb.AppendLine("""
                <span class="ql-formats">
                  <button class="ql-code-block" title="Code Block"></button>
                </span>
                """);
            }

            if (groups.HasFlag(ToolbarGroups.Links))
            {
                sb.AppendLine("""
                <span class="ql-formats">
                  <button class="ql-link" title="Insert Link"></button>
                </span>
                """);
            }

            if (groups.HasFlag(ToolbarGroups.Images))
            {
                sb.AppendLine("""
                <span class="ql-formats">
                  <button class="ql-image" title="Insert Image"></button>
                </span>
                """);
            }

            if (groups.HasFlag(ToolbarGroups.HorizontalRule))
            {
                // Quill does not have a built-in HR button — we add a custom one
                // handled in the init script via a custom Quill format
                sb.AppendLine("""
                <span class="ql-formats">
                  <button class="ql-hr" title="Horizontal Rule">
                    <svg viewBox="0 0 18 18">
                      <line class="ql-stroke" x1="2" x2="16" y1="9" y2="9"/>
                    </svg>
                  </button>
                </span>
                """);
            }

            if (groups.HasFlag(ToolbarGroups.ClearFormat))
            {
                sb.AppendLine("""
                <span class="ql-formats">
                  <button class="ql-clean" title="Clear Formatting"></button>
                </span>
                """);
            }

            if (groups.HasFlag(ToolbarGroups.History))
            {
                // Custom undo/redo buttons because Quill's history module doesn't
                // expose built-in toolbar buttons; we wire them up in the init script.
                sb.AppendLine("""
                <span class="ql-formats">
                  <button class="ql-undo" title="Undo (Ctrl+Z)">
                    <svg viewBox="0 0 18 18">
                      <polygon class="ql-fill ql-stroke" points="6 10 4 12 2 10 6 10"/>
                      <path class="ql-stroke" d="M8.09,13.91A4.6,4.6,0,0,0,9,14,5,5,0,1,0,4,9"/>
                    </svg>
                  </button>
                  <button class="ql-redo" title="Redo (Ctrl+Y)">
                    <svg viewBox="0 0 18 18">
                      <polygon class="ql-fill ql-stroke" points="12 10 14 12 16 10 12 10"/>
                      <path class="ql-stroke" d="M9.91,13.91A4.6,4.6,0,0,1,9,14,5,5,0,1,1,14,9"/>
                    </svg>
                  </button>
                </span>
                """);
            }

            // Right-aligned controls (word count, source view, fullscreen)
            var hasRightControls =
                groups.HasFlag(ToolbarGroups.WordCount) ||
                groups.HasFlag(ToolbarGroups.SourceCode) ||
                groups.HasFlag(ToolbarGroups.FullScreen);

            if (hasRightControls)
            {
                sb.AppendLine("""<span class="ql-formats rte-toolbar-right">""");

                if (groups.HasFlag(ToolbarGroups.WordCount))
                {
                    sb.AppendLine($"""
                    <span class="rte-word-count" id="{opts.Id}_wordcount"
                          title="Word count">0 words</span>
                    """);
                }

                if (groups.HasFlag(ToolbarGroups.SourceCode))
                {
                    sb.AppendLine("""
                    <button class="ql-source-toggle" title="Toggle HTML Source">
                      <svg viewBox="0 0 18 18">
                        <polyline class="ql-stroke" points="5 7 1 11 5 15"/>
                        <polyline class="ql-stroke" points="13 7 17 11 13 15"/>
                        <line    class="ql-stroke" x1="10" x2="8" y1="5" y2="17"/>
                      </svg>
                    </button>
                    """);
                }

                if (groups.HasFlag(ToolbarGroups.FullScreen))
                {
                    sb.AppendLine("""
                    <button class="ql-fullscreen" title="Toggle Fullscreen">
                      <svg viewBox="0 0 18 18">
                        <polyline class="ql-stroke" points="1 6 1 1 6 1"/>
                        <polyline class="ql-stroke" points="17 6 17 1 12 1"/>
                        <polyline class="ql-stroke" points="1 12 1 17 6 17"/>
                        <polyline class="ql-stroke" points="17 12 17 17 12 17"/>
                      </svg>
                    </button>
                    """);
                }

                sb.AppendLine("</span>");
            }

            sb.AppendLine("</div>"); // end toolbar
            return sb.ToString();
        }

        /// <summary>
        /// Builds the Quill editor surface <c>&lt;div&gt;</c> with inline height styles.
        /// </summary>
        private static string BuildEditorSurface(RichTextEditorOptions opts, string editorDivId)
        {
            var styles = new StringBuilder();

            if (opts.Height > 0) styles.Append($"height:{opts.Height}px;");
            if (opts.MinHeight > 0) styles.Append($"min-height:{opts.MinHeight}px;");
            if (opts.MaxHeight > 0) styles.Append($"max-height:{opts.MaxHeight}px;overflow-y:auto;");

            var styleAttr = styles.Length > 0 ? $""" style="{styles}" """ : string.Empty;

            return $"""<div id="{editorDivId}" class="rte-editor-surface"{styleAttr}></div>""";
        }

        /// <summary>
        /// Builds the hidden <c>&lt;input&gt;</c> that carries the editor's serialised value
        /// in the form POST. This is what the model binder reads.
        /// </summary>
        private static string BuildHiddenInput(RichTextEditorOptions opts, string inputId)
        {
            var sb = new StringBuilder();

            // Encode the initial value for safe embedding in an HTML attribute
            var encodedValue = HtmlEncoder.Default.Encode(opts.Value ?? string.Empty);

            sb.Append($"""
            <input type="hidden"
                   id="{inputId}"
                   name="{HtmlEncoder.Default.Encode(opts.Name ?? string.Empty)}"
                   class="rte-hidden-input"
                   value="{encodedValue}"
            """);

            if (opts.Required)
                sb.Append(" required");

            // Merge any extra HTML attributes
            if (opts.HtmlAttributes is { Count: > 0 })
            {
                foreach (var kv in opts.HtmlAttributes)
                {
                    sb.Append($""" {HtmlEncoder.Default.Encode(kv.Key)}="{HtmlEncoder.Default.Encode(kv.Value)}" """);
                }
            }

            sb.Append(" />");
            return sb.ToString();
        }

        /// <summary>
        /// Builds the character-counter display element shown below the editor.
        /// </summary>
        private string BuildCharCounter(RichTextEditorOptions opts)
        {
            return $"""
            <div class="rte-char-count" id="{opts.Id}_charcount">
              <span class="rte-current">0</span> / {_options.MaxContentLength:N0}
            </div>
            """;
        }

        // ─── Private: JavaScript ──────────────────────────────────────────────────

        /// <summary>
        /// Builds the <c>&lt;script&gt;</c> block that:
        /// <list type="bullet">
        ///   <item>Creates and configures the Quill instance</item>
        ///   <item>Sets initial content</item>
        ///   <item>Wires toolbar custom buttons (undo/redo/fullscreen/source)</item>
        ///   <item>Syncs content to the hidden input on every change</item>
        ///   <item>Handles image upload if enabled</item>
        ///   <item>Sets up auto-save to localStorage if enabled</item>
        ///   <item>Exposes the Quill instance at window.__rte[editorId]</item>
        ///   <item>Fires the user's ready callback</item>
        /// </list>
        /// </summary>
        /// <summary>
        /// Builds the &lt;script&gt; block that initializes the Quill editor.
        /// </summary>
        private string BuildInitScript(
            RichTextEditorOptions opts,
            string editorDivId,
            string inputId,
            string wrapperId)
        {
            var nonce = _options.CspNonce is not null
                ? $""" nonce="{HtmlEncoder.Default.Encode(_options.CspNonce)}" """
                : string.Empty;

            // Serialise options as JavaScript literals
            var quillTheme = opts.ToolbarStyle == ToolbarStyle.Bubble ? "bubble" : "snow";
            var toolbarConfig = opts.ToolbarStyle == ToolbarStyle.Standard && !opts.ReadOnly
                ? $"'{opts.Id}_toolbar'"
                : opts.ToolbarStyle == ToolbarStyle.Bubble
                    ? "true"
                    : "false";
            var placeholder = JsString(opts.Placeholder);
            var readOnly = opts.ReadOnly ? "true" : "false";
            var spellCheck = opts.SpellCheck ? "true" : "false";
            var outputFormat = opts.OutputFormat.ToString().ToLowerInvariant();
            var onChangeCb = opts.OnChangeCallback is not null ? JsString(opts.OnChangeCallback) : "null";
            var onReadyCb = opts.OnReadyCallback is not null ? JsString(opts.OnReadyCallback) : "null";
            var autoSave = opts.AutoSave ? "true" : "false";
            var autoSaveMs = opts.AutoSaveIntervalMs;
            var allowImages = opts.AllowImageUpload ? "true" : "false";
            var imageUploadUrl = opts.ImageUploadUrl is not null ? JsString(opts.ImageUploadUrl) : "null";
            var acceptTypes = JsString(opts.AcceptedImageTypes);
            var maxImgBytes = opts.MaxImageSizeBytes;
            var maxLen = _options.MaxContentLength;

            // Encode the initial HTML value to be safe inside a JS string
            var initialValue = JsString(opts.Value ?? string.Empty);

            return $@"
<script{nonce}>
(function () {{'use strict';

  /* ── Guard: ensure Quill is loaded ─────────────────────────────── */
  if (typeof Quill === 'undefined') {{
    console.error(
      '[RazorRichText] Quill.js is not loaded. ' +
      'Call @Html.RenderRichTextAssets() in your layout <head>, ' +
      'or set AutoIncludeScripts = true in AddRazorRichText().'
    );
    return;
  }}

  /* ── Element references ─────────────────────────────────────────── */
  var wrapperId   = '{wrapperId}';
  var editorDivId = '{editorDivId}';
  var inputId     = '{inputId}';
  var editorId    = '{opts.Id}';

  /* ── Configuration ──────────────────────────────────────────────── */
  var outputFormat   = '{outputFormat}';
  var maxLen         = {maxLen};
  var autoSave       = {autoSave};
  var autoSaveMs     = {autoSaveMs};
  var onChangeCb     = {onChangeCb};
  var onReadyCb      = {onReadyCb};
  var allowImages    = {allowImages};
  var imageUploadUrl = {imageUploadUrl};
  var acceptTypes    = {acceptTypes};
  var maxImgBytes    = {maxImgBytes};
  var initialValue   = {initialValue};

  /* ── Quill instantiation ────────────────────────────────────────── */
  var quill = new Quill('#' + editorDivId, {{
    theme: '{quillTheme}',
    placeholder: {placeholder},
    readOnly: {readOnly},
    modules: {{
      toolbar: {toolbarConfig},
      history: {{
        delay: 400,       // ms before a change is recorded as a separate history step
        maxStack: 100,    // maximum undo/redo history depth
        userOnly: true    // only record user-initiated changes
      }},
      clipboard: {{
        matchVisual: false  // paste without inheriting visual formatting
      }}
    }}
  }});

  /* ── Set initial content (from server-rendered model value) ──────── */
  if (initialValue) {{
    quill.root.innerHTML = initialValue;
  }}

  /* ── Spell-check ────────────────────────────────────────────────── */
  quill.root.setAttribute('spellcheck', {spellCheck});

  /* ── Sync content to hidden input ───────────────────────────────── */
  function syncToInput() {{
    var inputEl = document.getElementById(inputId);
    if (!inputEl) return;

    var content;
    switch (outputFormat) {{
      case 'html':
        var raw = quill.root.innerHTML;
        content = (raw === '<p><br></p>' || raw === '<p></p>') ? '' : raw;
        break;
      case 'delta':
        content = JSON.stringify(quill.getContents());
        break;
      case 'plaintext':
        content = quill.getText().trimEnd();
        break;
      case 'markdown':
        content = quill.root.innerHTML;
        break;
      default:
        content = quill.root.innerHTML;
    }}

    inputEl.value = content;
    updateCounters();
  }}

  /* ── Counter updates ────────────────────────────────────────────── */
  function updateCounters() {{
    var text  = quill.getText();
    var chars = Math.max(0, text.length - 1);
    var words = text.trim() === '' ? 0
      : text.trim().split(/\s+/).filter(Boolean).length;

    var charEl = document.getElementById(editorId + '_charcount');
    if (charEl) {{
      var currentEl = charEl.querySelector('.rte-current');
      if (currentEl) currentEl.textContent = chars;
      charEl.classList.toggle('rte-over-limit', maxLen > 0 && chars > maxLen);
    }}

    var wdEl = document.getElementById(editorId + '_wordcount');
    if (wdEl) {{
      wdEl.textContent = words + (words === 1 ? ' word' : ' words');
    }}
  }}

  /* ── Max length enforcement ─────────────────────────────────────── */
  if (maxLen > 0) {{
    quill.on('text-change', function (delta, old, source) {{
      if (source !== 'user') return;
      var len = quill.getText().length - 1;
      if (len > maxLen) {{
        quill.deleteText(maxLen, len - maxLen, 'silent');
      }}
    }});
  }}

  /* ── Text-change event ──────────────────────────────────────────── */
  quill.on('text-change', function () {{
    syncToInput();
    if (onChangeCb && typeof window[onChangeCb] === 'function') {{
      window[onChangeCb](quill.root.innerHTML, quill, editorId);
    }}
  }});

  /* ── Custom toolbar button wiring ───────────────────────────────── */
  var toolbar = document.getElementById(editorId + '_toolbar');
  if (toolbar) {{

    var undoBtn = toolbar.querySelector('.ql-undo');
    if (undoBtn) undoBtn.addEventListener('click', function () {{ quill.history.undo(); }});

    var redoBtn = toolbar.querySelector('.ql-redo');
    if (redoBtn) redoBtn.addEventListener('click', function () {{ quill.history.redo(); }});

    var hrBtn = toolbar.querySelector('.ql-hr');
    if (hrBtn) {{
      hrBtn.addEventListener('click', function () {{
        var range = quill.getSelection(true);
        if (range) {{
          quill.insertText(range.index, '\n', 'user');
          quill.insertEmbed(range.index + 1, 'divider', true, 'user');
          quill.setSelection(range.index + 2, 0, 'silent');
        }}
      }});
    }}

    var fsBtn = toolbar.querySelector('.ql-fullscreen');
    if (fsBtn) {{
      fsBtn.addEventListener('click', function () {{
        var wrapper = document.getElementById(wrapperId);
        var isFs = wrapper.classList.toggle('rte-fullscreen');
        fsBtn.setAttribute('title', isFs ? 'Exit Fullscreen' : 'Toggle Fullscreen');
        quill.update();
      }});
      document.addEventListener('keydown', function (e) {{
        if (e.key === 'Escape') {{
          var wrapper = document.getElementById(wrapperId);
          if (wrapper && wrapper.classList.contains('rte-fullscreen')) {{
            wrapper.classList.remove('rte-fullscreen');
            fsBtn.setAttribute('title', 'Toggle Fullscreen');
            quill.update();
          }}
        }}
      }});
    }}

    var srcBtn = toolbar.querySelector('.ql-source-toggle');
    if (srcBtn) {{
      srcBtn.addEventListener('click', function () {{
        var srcArea = document.getElementById(editorId + '_source');
        if (!srcArea) {{
          srcArea = document.createElement('textarea');
          srcArea.id        = editorId + '_source';
          srcArea.className = 'rte-source-editor';
          srcArea.style.display = 'none';
          var edDiv = document.getElementById(editorDivId);
          edDiv.insertAdjacentElement('afterend', srcArea);
        }}

        var editorDiv = document.getElementById(editorDivId);
        var isShowing = srcArea.style.display !== 'none';

        if (isShowing) {{
          quill.root.innerHTML = srcArea.value;
          srcArea.style.display  = 'none';
          editorDiv.style.display = '';
          srcBtn.classList.remove('ql-active');
          syncToInput();
        }} else {{
          srcArea.value = quill.root.innerHTML;
          srcArea.style.display  = 'block';
          editorDiv.style.display = 'none';
          srcBtn.classList.add('ql-active');
        }}
      }});
    }}

  }}

  /* ── Image upload ───────────────────────────────────────────────── */
  if (allowImages && imageUploadUrl) {{
    var tb = quill.getModule('toolbar');
    if (tb) {{
      tb.addHandler('image', function () {{
        var fileInput = document.createElement('input');
        fileInput.setAttribute('type', 'file');
        fileInput.setAttribute('accept', acceptTypes);
        fileInput.click();

        fileInput.onchange = function () {{
          var file = fileInput.files && fileInput.files[0];
          if (!file) return;

          if (maxImgBytes > 0 && file.size > maxImgBytes) {{
            alert('Image is too large. Maximum size: ' + (maxImgBytes / 1048576).toFixed(1) + ' MB');
            return;
          }}

          var formData = new FormData();
          formData.append('file', file);

          fetch(imageUploadUrl, {{ method: 'POST', body: formData }})
            .then(function (r) {{ return r.json(); }})
            .then(function (data) {{
              if (!data.url) throw new Error('Server did not return a url property.');
              var range = quill.getSelection(true);
              quill.insertEmbed(range ? range.index : 0, 'image', data.url, 'user');
            }})
            .catch(function (err) {{
              console.error('[RazorRichText] Image upload failed:', err);
            }});
        }};
      }});
    }}
  }}

  /* ── Auto-save to localStorage ──────────────────────────────────── */
  if (autoSave) {{
    var lsKey = 'rte_autosave_' + editorId;

    if (!initialValue) {{
      try {{
        var saved = localStorage.getItem(lsKey);
        if (saved) {{
          quill.root.innerHTML = saved;
          syncToInput();
        }}
      }} catch (e) {{ }}
    }}

    setInterval(function () {{
      try {{
        localStorage.setItem(lsKey, quill.root.innerHTML);
      }} catch (e) {{}}
    }}, autoSaveMs);
  }}

  /* ── Expose the Quill instance globally ─────────────────────────── */
  window.__rte = window.__rte || {{}};
  window.__rte[editorId] = quill;

  /* ── Fire the ready callback ─────────────────────────────────────── */
  if (onReadyCb && typeof window[onReadyCb] === 'function') {{
    window[onReadyCb](quill, editorId);
  }}

  /* ── Initial sync ─────────────────────────────────────────────────── */
  syncToInput();

}})();
</script>";
        }
        // ─── Private: CSS ─────────────────────────────────────────────────────────

        /// <summary>
        /// Returns the library's custom CSS injected once per page.
        /// Uses CSS custom properties (variables) to allow theming overrides
        /// from the host application's stylesheet.
        /// </summary>
        private static string BuildEditorCss() => """
        /* ── RazorRichText base styles ─────────────────────────────────────── */

        /* Outer wrapper */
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

        /* Focus ring on the wrapper when editor has focus */
        .rte-wrapper:focus-within {
          border-color: var(--rte-focus-border);
          box-shadow:   0 0 0 3px var(--rte-focus-ring);
        }

        /* ── Toolbar ───────────────────────────────────────────────────────── */
        .rte-toolbar {
          background:   var(--rte-toolbar-bg);
          border-bottom: 1px solid var(--rte-border);
          padding:      4px 8px;
          display:      flex;
          flex-wrap:    wrap;
          align-items:  center;
          gap:          2px;
          user-select:  none;
        }

        /* Right-align the last group in the toolbar */
        .rte-toolbar-right {
          margin-left: auto;
          display:     flex;
          align-items: center;
          gap:         4px;
        }

        /* Hover + active states for toolbar buttons */
        .rte-toolbar .ql-formats button:hover,
        .rte-toolbar .ql-formats button.ql-active {
          background:    var(--rte-btn-hover);
          border-radius: 4px;
        }

        /* Word count chip */
        .rte-word-count {
          font-size:  11px;
          color:      var(--rte-placeholder);
          padding:    2px 6px;
          white-space: nowrap;
        }

        /* ── Editor surface (Quill editable area) ──────────────────────────── */
        .rte-editor-surface {
          background: var(--rte-bg);
          color:      var(--rte-text);
        }

        .rte-editor-surface .ql-editor {
          min-height:  inherit;
          font-family: var(--rte-font);
          font-size:   14px;
          line-height: 1.65;
          color:       var(--rte-text);
          padding:     14px 18px;
        }

        /* Placeholder text */
        .rte-editor-surface .ql-editor.ql-blank::before {
          color:      var(--rte-placeholder);
          font-style: normal;
        }

        /* Remove default Quill borders — the wrapper handles the border */
        .rte-wrapper .ql-toolbar.ql-snow,
        .rte-wrapper .ql-container.ql-snow,
        .rte-wrapper .ql-container.ql-bubble {
          border: none;
        }

        /* ── Fullscreen mode ───────────────────────────────────────────────── */
        .rte-fullscreen {
          position:         fixed !important;
          inset:            0 !important;
          z-index:          9999;
          border-radius:    0 !important;
          display:          flex;
          flex-direction:   column;
        }

        .rte-fullscreen .rte-editor-surface {
          flex:       1;
          overflow-y: auto;
        }

        /* ── Source / HTML editor textarea ─────────────────────────────────── */
        .rte-source-editor {
          display:     block;
          width:       100%;
          padding:     14px 18px;
          font-family: 'Cascadia Code', 'Fira Code', 'Consolas', 'Courier New', monospace;
          font-size:   13px;
          line-height: 1.5;
          border:      none;
          resize:      vertical;
          min-height:  200px;
          background:  var(--rte-bg);
          color:       var(--rte-text);
          outline:     none;
        }

        /* ── Character counter bar ─────────────────────────────────────────── */
        .rte-char-count {
          padding:       3px 12px;
          font-size:     11px;
          text-align:    right;
          color:         var(--rte-placeholder);
          background:    var(--rte-toolbar-bg);
          border-top:    1px solid var(--rte-border);
        }

        .rte-char-count.rte-over-limit .rte-current {
          color:       #cf222e;
          font-weight: 700;
        }

        /* ── Dark theme overrides ──────────────────────────────────────────── */
        .rte-theme-dark {
          --rte-bg:          #1e1e1e;
          --rte-border:      #3a3a3a;
          --rte-toolbar-bg:  #252526;
          --rte-text:        #d4d4d4;
          --rte-placeholder: #6b6b6b;
          --rte-btn-hover:   #2d2d2d;
          --rte-focus-ring:  rgba(30,120,255,0.25);
          --rte-focus-border:#1e78ff;
          --rte-shadow:      0 1px 4px rgba(0,0,0,0.5);
        }

        /* Dark: re-colour Quill SVG icons */
        .rte-theme-dark .ql-snow .ql-stroke { stroke: #d4d4d4; }
        .rte-theme-dark .ql-snow .ql-fill   { fill:   #d4d4d4; }
        .rte-theme-dark .ql-snow .ql-picker-label { color: #d4d4d4; }
        .rte-theme-dark .ql-snow .ql-picker-options {
          background: #252526;
          border:     1px solid #3a3a3a;
        }
        .rte-theme-dark .ql-snow .ql-picker-item:hover {
          background: #2d2d2d;
          color:      #d4d4d4;
        }

        /* ── High-contrast theme overrides ────────────────────────────────── */
        .rte-theme-hc {
          --rte-bg:          #000000;
          --rte-border:      #ffffff;
          --rte-toolbar-bg:  #000000;
          --rte-text:        #ffffff;
          --rte-placeholder: #aaaaaa;
          --rte-btn-hover:   #333333;
          --rte-focus-ring:  rgba(255,255,0,0.4);
          --rte-focus-border:#ffff00;
          --rte-shadow:      none;
        }

        .rte-theme-hc .ql-snow .ql-stroke { stroke: #ffffff; }
        .rte-theme-hc .ql-snow .ql-fill   { fill:   #ffffff; }
        .rte-theme-hc .ql-snow .ql-picker-label { color: #ffffff; }
        .rte-theme-hc .ql-snow .ql-picker-options {
          background: #000;
          border:     2px solid #fff;
        }
        """;

        // ─── Private: utilities ───────────────────────────────────────────────────

        /// <summary>Returns the CSS class name corresponding to the given <paramref name="theme"/>.</summary>
        private static string ThemeCssClass(RichTextTheme theme) => theme switch
        {
            RichTextTheme.Dark => "rte-theme-dark",
            RichTextTheme.HighContrast => "rte-theme-hc",
            _ => "rte-theme-light"
        };

        /// <summary>
        /// Encodes a .NET string as a JavaScript string literal (including the surrounding quotes).
        /// Escapes backslashes, single quotes, newlines, and carriage returns to prevent
        /// script injection via user-controlled values.
        /// </summary>
        /// <param name="value">The .NET string to encode.</param>
        /// <returns>A JavaScript string literal, e.g. <c>'Hello world'</c>.</returns>
        private static string JsString(string value)
        {
            var escaped = value
                .Replace("\\", "\\\\")   // backslash must be first
                .Replace("'", "\\'")    // single quote (our string delimiter)
                .Replace("\r", "\\r")   // carriage return
                .Replace("\n", "\\n")   // newline
                .Replace("</", "<\\/"); // prevent </script> injection

            return $"'{escaped}'";
        }
    }

}
