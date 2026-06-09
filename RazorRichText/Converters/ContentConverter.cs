using System.Text;
using HtmlAgilityPack;
using Markdig;
using RazorRichText.Models;

namespace RazorRichText.Converters
{

    /// <summary>
    /// Converts rich text content between <see cref="ContentFormat"/> formats.
    /// </summary>
    /// <remarks>
    /// All conversions are one-way transformations; round-tripping (e.g. HTML → Markdown → HTML)
    /// may result in minor formatting differences because HTML is richer than CommonMark Markdown.
    /// </remarks>
    public interface IContentConverter
    {
        /// <summary>
        /// Converts an HTML string to CommonMark-compatible Markdown.
        /// </summary>
        /// <param name="html">HTML input. May be <c>null</c> or empty.</param>
        /// <returns>A <see cref="ConversionResult"/> with the Markdown string on success.</returns>
        ConversionResult HtmlToMarkdown(string? html);

        /// <summary>
        /// Converts a Markdown string to HTML using the Markdig extended CommonMark pipeline.
        /// </summary>
        /// <param name="markdown">Markdown input. May be <c>null</c> or empty.</param>
        /// <returns>A <see cref="ConversionResult"/> with the HTML string on success.</returns>
        ConversionResult MarkdownToHtml(string? markdown);

        /// <summary>
        /// Strips all HTML tags from <paramref name="html"/> and returns plain text
        /// with HTML entities decoded and sensible line breaks inserted at block elements.
        /// </summary>
        /// <param name="html">HTML input. May be <c>null</c> or empty.</param>
        /// <returns>A <see cref="ConversionResult"/> with the plain-text string on success.</returns>
        ConversionResult HtmlToPlainText(string? html);

        /// <summary>
        /// Converts content from one <see cref="ContentFormat"/> to another.
        /// </summary>
        /// <param name="content">Source content string.</param>
        /// <param name="from">Format of <paramref name="content"/>.</param>
        /// <param name="to">Target format.</param>
        /// <returns>A <see cref="ConversionResult"/> with the converted content on success.</returns>
        ConversionResult Convert(string? content, ContentFormat from, ContentFormat to);

        /// <summary>
        /// Extracts a plain-text excerpt from an HTML string, truncated at a word boundary.
        /// Suitable for SEO meta-descriptions, search result previews, and feed summaries.
        /// </summary>
        /// <param name="html">HTML to extract from. May be <c>null</c> or empty.</param>
        /// <param name="maxLength">
        /// Maximum length of the returned excerpt in characters (default 160).
        /// An ellipsis character is appended when truncation occurs.
        /// </param>
        /// <returns>Plain-text excerpt, at most <paramref name="maxLength"/> characters long.</returns>
        string GetExcerpt(string? html, int maxLength = 160);

        /// <summary>
        /// Counts the number of words in an HTML string by stripping tags first.
        /// </summary>
        /// <param name="html">HTML input. May be <c>null</c> or empty.</param>
        /// <returns>Word count as a non-negative integer.</returns>
        int CountWords(string? html);
    }

    /// <summary>
    /// Default implementation of <see cref="IContentConverter"/>.
    /// Registered as a transient service by <see cref="Extensions.ServiceCollectionExtensions.AddRazorRichText(Microsoft.Extensions.DependencyInjection.IServiceCollection)"/>.
    /// </summary>
    public sealed class ContentConverter : IContentConverter
    {
        // Shared Markdig pipeline with advanced extensions enabled (tables, auto-links, etc.)
        // Built once as a static field — MarkdownPipeline is thread-safe and expensive to create.
        private static readonly MarkdownPipeline MarkdownPipeline =
            new MarkdownPipelineBuilder()
                .UseAdvancedExtensions()   // tables, footnotes, definition lists, etc.
                .UseAutoLinks()            // auto-detect bare URLs
                .UseEmphasisExtras()       // ~strikethrough~, ^superscript^, ~subscript~
                .Build();

        // HTML block elements — used to decide when to insert newlines during text extraction
        private static readonly HashSet<string> BlockElements = new(StringComparer.OrdinalIgnoreCase)
    {
        "p", "div", "section", "article", "header", "footer", "main", "aside", "nav",
        "h1", "h2", "h3", "h4", "h5", "h6",
        "ul", "ol", "li",
        "blockquote", "pre",
        "table", "tr", "td", "th", "thead", "tbody", "tfoot",
        "figure", "figcaption",
        "hr", "br"
    };

        // ─── Public API ───────────────────────────────────────────────────────────

        /// <inheritdoc />
        public ConversionResult HtmlToMarkdown(string? html)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(html))
                    return Ok(string.Empty, ContentFormat.Markdown);

                var markdown = WalkHtmlToMarkdown(html).Trim();
                return Ok(markdown, ContentFormat.Markdown);
            }
            catch (Exception ex)
            {
                return Fail(ContentFormat.Markdown, ex.Message);
            }
        }

        /// <inheritdoc />
        public ConversionResult MarkdownToHtml(string? markdown)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(markdown))
                    return Ok(string.Empty, ContentFormat.Html);

                var html = Markdown.ToHtml(markdown, MarkdownPipeline);
                return Ok(html, ContentFormat.Html);
            }
            catch (Exception ex)
            {
                return Fail(ContentFormat.Html, ex.Message);
            }
        }

        /// <inheritdoc />
        public ConversionResult HtmlToPlainText(string? html)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(html))
                    return Ok(string.Empty, ContentFormat.PlainText);

                var text = ExtractPlainText(html).Trim();
                return Ok(text, ContentFormat.PlainText);
            }
            catch (Exception ex)
            {
                return Fail(ContentFormat.PlainText, ex.Message);
            }
        }

        /// <inheritdoc />
        public ConversionResult Convert(string? content, ContentFormat from, ContentFormat to)
        {
            // Same format → return as-is
            if (from == to)
                return Ok(content ?? string.Empty, to);

            return (from, to) switch
            {
                (ContentFormat.Html, ContentFormat.Markdown) => HtmlToMarkdown(content),
                (ContentFormat.Html, ContentFormat.PlainText) => HtmlToPlainText(content),
                (ContentFormat.Html, ContentFormat.Delta) => Fail(ContentFormat.Delta,
                    "HTML → Delta conversion requires the Quill.js client-side API; " +
                    "perform this conversion in JavaScript using quill.clipboard.convert(html)."),

                (ContentFormat.Markdown, ContentFormat.Html) => MarkdownToHtml(content),
                (ContentFormat.Markdown, ContentFormat.PlainText) =>
                    HtmlToPlainText(Markdown.ToHtml(content ?? string.Empty, MarkdownPipeline)),
                (ContentFormat.Markdown, ContentFormat.Delta) => Fail(ContentFormat.Delta,
                    "Markdown → Delta conversion is not supported server-side."),

                (ContentFormat.PlainText, ContentFormat.Html) => Ok(
                    WrapPlainTextInParagraphs(content ?? string.Empty), ContentFormat.Html),
                (ContentFormat.PlainText, ContentFormat.Markdown) => Ok(
                    content ?? string.Empty, ContentFormat.Markdown),   // plain text is valid Markdown

                _ => Fail(to, $"Conversion from '{from}' to '{to}' is not supported.")
            };
        }

        /// <inheritdoc />
        public string GetExcerpt(string? html, int maxLength = 160)
        {
            if (string.IsNullOrWhiteSpace(html)) return string.Empty;

            var plain = ExtractPlainText(html).Trim();

            if (plain.Length <= maxLength) return plain;

            // Truncate at the last whitespace boundary within maxLength
            var truncated = plain[..maxLength];
            var lastSpace = truncated.LastIndexOf(' ');

            return lastSpace > 0
                ? truncated[..lastSpace] + "…"
                : truncated + "…";
        }

        /// <inheritdoc />
        public int CountWords(string? html)
        {
            if (string.IsNullOrWhiteSpace(html)) return 0;

            var text = ExtractPlainText(html).Trim();

            if (string.IsNullOrWhiteSpace(text)) return 0;

            // Split on one-or-more whitespace characters
            return text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
        }

        // ─── Private: plain-text extraction ──────────────────────────────────────

        /// <summary>
        /// Recursively walks the HTML node tree and builds a plain-text string,
        /// inserting newlines at block-level elements to preserve paragraph structure.
        /// </summary>
        private static string ExtractPlainText(string html)
        {
            var doc = new HtmlDocument();
            doc.LoadHtml(html);

            var sb = new StringBuilder();
            WalkTextExtraction(doc.DocumentNode, sb);

            // Collapse consecutive blank lines to a single blank line
            var text = System.Text.RegularExpressions.Regex.Replace(
                sb.ToString(), @"\n{3,}", "\n\n");

            return text.Trim();
        }

        private static void WalkTextExtraction(HtmlNode node, StringBuilder sb)
        {
            switch (node.NodeType)
            {
                case HtmlNodeType.Text:
                    // Decode HTML entities (&amp; → &, &lt; → <, etc.)
                    var text = HtmlEntity.DeEntitize(node.InnerText);
                    if (!string.IsNullOrEmpty(text))
                        sb.Append(text);
                    break;

                case HtmlNodeType.Element:
                    var name = node.Name.ToLowerInvariant();

                    // Insert a newline before block elements (if we have content already)
                    if (BlockElements.Contains(name) && sb.Length > 0)
                        sb.AppendLine();

                    foreach (var child in node.ChildNodes)
                        WalkTextExtraction(child, sb);

                    // Insert a newline after block elements
                    if (BlockElements.Contains(name))
                        sb.AppendLine();
                    break;

                default:
                    foreach (var child in node.ChildNodes)
                        WalkTextExtraction(child, sb);
                    break;
            }
        }

        // ─── Private: HTML → Markdown conversion ─────────────────────────────────

        /// <summary>
        /// Parses <paramref name="html"/> with HtmlAgilityPack and walks the node tree,
        /// emitting Markdown syntax strings into a <see cref="StringBuilder"/>.
        /// </summary>
        private static string WalkHtmlToMarkdown(string html)
        {
            var doc = new HtmlDocument();
            doc.LoadHtml(html);

            var sb = new StringBuilder();
            ConvertNodeToMarkdown(doc.DocumentNode, sb, listDepth: 0, orderedIndex: null);
            return sb.ToString();
        }

        /// <summary>
        /// Recursively converts a single <see cref="HtmlNode"/> to Markdown,
        /// writing the result into <paramref name="sb"/>.
        /// </summary>
        /// <param name="node">Node to convert.</param>
        /// <param name="sb">Output buffer.</param>
        /// <param name="listDepth">Current nesting depth of lists (0 = top-level).</param>
        /// <param name="orderedIndex">
        /// Current 1-based counter for ordered list items, or <c>null</c> for unordered lists.
        /// </param>
        private static void ConvertNodeToMarkdown(
            HtmlNode node,
            StringBuilder sb,
            int listDepth,
            int? orderedIndex)
        {
            switch (node.NodeType)
            {
                case HtmlNodeType.Text:
                    var text = HtmlEntity.DeEntitize(node.InnerText);
                    if (!string.IsNullOrEmpty(text))
                        sb.Append(text);
                    return;

                case HtmlNodeType.Document:
                    foreach (var child in node.ChildNodes)
                        ConvertNodeToMarkdown(child, sb, listDepth, orderedIndex);
                    return;

                case HtmlNodeType.Element:
                    ConvertElementToMarkdown(node, sb, listDepth);
                    return;
            }
        }

        private static void ConvertElementToMarkdown(HtmlNode node, StringBuilder sb, int depth)
        {
            switch (node.Name.ToLowerInvariant())
            {
                // ── Headings ──────────────────────────────────────────────────────
                case "h1": EmitHeading(node, sb, depth, 1); break;
                case "h2": EmitHeading(node, sb, depth, 2); break;
                case "h3": EmitHeading(node, sb, depth, 3); break;
                case "h4": EmitHeading(node, sb, depth, 4); break;
                case "h5": EmitHeading(node, sb, depth, 5); break;
                case "h6": EmitHeading(node, sb, depth, 6); break;

                // ── Paragraph ─────────────────────────────────────────────────────
                case "p":
                    ConvertChildren(node, sb, depth);
                    sb.Append("\n\n");
                    break;

                // ── Line break ────────────────────────────────────────────────────
                case "br":
                    sb.Append("  \n"); // two trailing spaces = hard line break in Markdown
                    break;

                // ── Inline formatting ─────────────────────────────────────────────
                case "strong":
                case "b":
                    sb.Append("**"); ConvertChildren(node, sb, depth); sb.Append("**");
                    break;

                case "em":
                case "i":
                    sb.Append('*'); ConvertChildren(node, sb, depth); sb.Append('*');
                    break;

                case "s":
                case "del":
                    sb.Append("~~"); ConvertChildren(node, sb, depth); sb.Append("~~");
                    break;

                case "u":
                    // Markdown has no native underline — preserve as HTML
                    sb.Append("<u>"); ConvertChildren(node, sb, depth); sb.Append("</u>");
                    break;

                case "mark":
                    sb.Append("=="); ConvertChildren(node, sb, depth); sb.Append("==");
                    break;

                case "sub":
                    sb.Append("~"); ConvertChildren(node, sb, depth); sb.Append("~");
                    break;

                case "sup":
                    sb.Append("^"); ConvertChildren(node, sb, depth); sb.Append("^");
                    break;

                // ── Code ──────────────────────────────────────────────────────────
                case "code":
                    // Check if this is inside <pre> — if so don't add extra backticks
                    if (node.ParentNode?.Name?.ToLowerInvariant() == "pre")
                        ConvertChildren(node, sb, depth);
                    else
                    { sb.Append('`'); ConvertChildren(node, sb, depth); sb.Append('`'); }
                    break;

                case "pre":
                    var langClass = node.SelectSingleNode(".//code")?
                        .GetAttributeValue("class", "") ?? "";
                    // Extract language from "language-xxx" class convention
                    var lang = langClass.StartsWith("language-", StringComparison.OrdinalIgnoreCase)
                        ? langClass["language-".Length..]
                        : string.Empty;
                    sb.Append($"```{lang}\n");
                    ConvertChildren(node, sb, depth);
                    sb.Append("\n```\n\n");
                    break;

                // ── Blockquote ────────────────────────────────────────────────────
                case "blockquote":
                    foreach (var line in GetChildrenText(node).Split('\n'))
                    {
                        var trimmed = line.TrimEnd();
                        sb.Append(trimmed.Length > 0 ? $"> {trimmed}\n" : ">\n");
                    }
                    sb.AppendLine();
                    break;

                // ── Horizontal rule ───────────────────────────────────────────────
                case "hr":
                    sb.Append("\n---\n\n");
                    break;

                // ── Anchor ────────────────────────────────────────────────────────
                case "a":
                    var href = node.GetAttributeValue("href", "#");
                    var title = node.GetAttributeValue("title", string.Empty);
                    var linkTitle = string.IsNullOrEmpty(title) ? string.Empty : $" \"{title}\"";
                    sb.Append('[');
                    ConvertChildren(node, sb, depth);
                    sb.Append($"]({href}{linkTitle})");
                    break;

                // ── Image ─────────────────────────────────────────────────────────
                case "img":
                    var src = node.GetAttributeValue("src", string.Empty);
                    var alt = node.GetAttributeValue("alt", string.Empty);
                    sb.Append($"![{alt}]({src})");
                    break;

                // ── Lists ─────────────────────────────────────────────────────────
                case "ul":
                    ConvertList(node, sb, depth, ordered: false);
                    break;

                case "ol":
                    ConvertList(node, sb, depth, ordered: true);
                    break;

                case "li":
                    // li is handled inside ConvertList; fall through to children if called directly
                    ConvertChildren(node, sb, depth);
                    break;

                // ── Table ─────────────────────────────────────────────────────────
                case "table":
                    ConvertTable(node, sb);
                    break;

                // ── Figure / figcaption ───────────────────────────────────────────
                case "figure":
                    ConvertChildren(node, sb, depth);
                    sb.AppendLine();
                    break;

                case "figcaption":
                    sb.Append('*');
                    ConvertChildren(node, sb, depth);
                    sb.Append("*\n");
                    break;

                // ── Default: recurse into children ────────────────────────────────
                default:
                    ConvertChildren(node, sb, depth);
                    break;
            }
        }

        // ── Helpers for markdown conversion ──────────────────────────────────────

        private static void EmitHeading(HtmlNode node, StringBuilder sb, int depth, int level)
        {
            sb.Append(new string('#', level) + " ");
            ConvertChildren(node, sb, depth);
            sb.Append("\n\n");
        }

        private static void ConvertList(HtmlNode listNode, StringBuilder sb, int depth, bool ordered)
        {
            int index = 1;
            var indent = new string(' ', depth * 2);

            foreach (var child in listNode.ChildNodes)
            {
                if (!child.Name.Equals("li", StringComparison.OrdinalIgnoreCase)) continue;

                var prefix = ordered ? $"{index++}. " : "- ";
                sb.Append(indent + prefix);
                ConvertChildren(child, sb, depth + 1);
                sb.AppendLine();
            }

            sb.AppendLine();
        }

        private static void ConvertTable(HtmlNode tableNode, StringBuilder sb)
        {
            // Collect all <tr> rows
            var rows = tableNode.SelectNodes(".//tr");
            if (rows == null || rows.Count == 0) return;

            bool isFirstRow = true;

            foreach (var row in rows)
            {
                // Accept both <th> and <td> in any row
                var cells = row.SelectNodes(".//th|.//td");
                if (cells == null) continue;

                sb.Append("| ");
                sb.Append(string.Join(" | ", cells.Select(c => GetChildrenText(c).Trim())));
                sb.AppendLine(" |");

                // After the first row emit a separator row (|---|---|)
                if (isFirstRow)
                {
                    sb.Append("| ");
                    sb.Append(string.Join(" | ", cells.Select(_ => "---")));
                    sb.AppendLine(" |");
                    isFirstRow = false;
                }
            }

            sb.AppendLine();
        }

        /// <summary>Converts all children of <paramref name="node"/> to Markdown text.</summary>
        private static void ConvertChildren(HtmlNode node, StringBuilder sb, int depth)
        {
            foreach (var child in node.ChildNodes)
                ConvertNodeToMarkdown(child, sb, depth, orderedIndex: null);
        }

        /// <summary>Gets the Markdown text produced by converting a node's children.</summary>
        private static string GetChildrenText(HtmlNode node)
        {
            var sb = new StringBuilder();
            ConvertChildren(node, sb, depth: 0);
            return sb.ToString();
        }

        // ─── Private: plain text → HTML ───────────────────────────────────────────

        /// <summary>
        /// Wraps plain text in <c>&lt;p&gt;</c> tags, splitting on blank lines.
        /// Inline line breaks are converted to <c>&lt;br&gt;</c>.
        /// </summary>
        private static string WrapPlainTextInParagraphs(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;

            var sb = new StringBuilder();

            // Split on blank lines to get paragraph blocks
            var paragraphs = System.Text.RegularExpressions.Regex
                .Split(text.Trim(), @"\r?\n\s*\r?\n");

            foreach (var para in paragraphs)
            {
                if (string.IsNullOrWhiteSpace(para)) continue;

                // Within a paragraph, turn single newlines into <br>
                var encoded = System.Net.WebUtility.HtmlEncode(para.Trim())
                    .Replace("\r\n", "<br>")
                    .Replace("\n", "<br>")
                    .Replace("\r", "<br>");

                sb.Append($"<p>{encoded}</p>\n");
            }

            return sb.ToString();
        }

        // ─── Private: result factories ────────────────────────────────────────────

        private static ConversionResult Ok(string content, ContentFormat format) =>
            new() { Content = content, Format = format, Success = true };

        private static ConversionResult Fail(ContentFormat format, string error) =>
            new() { Content = string.Empty, Format = format, Success = false, Error = error };
    }

}
