using System.ComponentModel.DataAnnotations;
using HtmlAgilityPack;

namespace RazorRichText.Models
{
    /// <summary>
    /// Validates that a rich text field's plain-text character count does not exceed
    /// <see cref="MaxLength"/> characters. HTML tags are not counted — only the visible text.
    /// </summary>
    /// <example>
    /// <code>
    /// [MaxRichTextLength(5000, ErrorMessage = "Content must not exceed 5,000 characters.")]
    /// public string Body { get; set; } = string.Empty;
    /// </code>
    /// </example>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter,
        AllowMultiple = false)]
    public sealed class MaxRichTextLengthAttribute : ValidationAttribute
    {
        /// <summary>Maximum number of plain-text characters allowed.</summary>
        public int MaxLength { get; }

        /// <summary>
        /// Initialises the attribute with a maximum plain-text character length.
        /// </summary>
        /// <param name="maxLength">Maximum number of characters (must be &gt; 0).</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="maxLength"/> is less than 1.
        /// </exception>
        public MaxRichTextLengthAttribute(int maxLength)
        {
            if (maxLength < 1)
                throw new ArgumentOutOfRangeException(nameof(maxLength), "maxLength must be greater than zero.");

            MaxLength = maxLength;
            ErrorMessage = $"The {{0}} field must not exceed {maxLength:N0} characters.";
        }

        /// <inheritdoc />
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            var html = value as string;

            // Empty content is valid — use [RequiredRichText] to enforce non-empty
            if (string.IsNullOrWhiteSpace(html))
                return ValidationResult.Success;

            var plainText = ExtractPlainText(html);

            if (plainText.Length > MaxLength)
                return new ValidationResult(FormatErrorMessage(validationContext.DisplayName));

            return ValidationResult.Success;
        }

        private static string ExtractPlainText(string html)
        {
            var doc = new HtmlDocument();
            doc.LoadHtml(html);
            return HtmlEntity.DeEntitize(doc.DocumentNode.InnerText);
        }
    }

}
