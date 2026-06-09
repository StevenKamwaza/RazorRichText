using System.ComponentModel.DataAnnotations;
using HtmlAgilityPack;

namespace RazorRichText.Models
{
    /// <summary>
    /// Validates that a rich text field's plain-text character count is at least
    /// <see cref="MinLength"/> characters. HTML tags are not counted — only visible text.
    /// </summary>
    /// <example>
    /// <code>
    /// [MinRichTextLength(100, ErrorMessage = "Content must be at least 100 characters.")]
    /// public string Body { get; set; } = string.Empty;
    /// </code>
    /// </example>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter,
        AllowMultiple = false)]
    public sealed class MinRichTextLengthAttribute : ValidationAttribute
    {
        /// <summary>Minimum number of plain-text characters required.</summary>
        public int MinLength { get; }

        /// <summary>
        /// Initialises the attribute with a minimum plain-text character length.
        /// </summary>
        /// <param name="minLength">Minimum number of characters (must be &gt; 0).</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="minLength"/> is less than 1.
        /// </exception>
        public MinRichTextLengthAttribute(int minLength)
        {
            if (minLength < 1)
                throw new ArgumentOutOfRangeException(nameof(minLength), "minLength must be greater than zero.");

            MinLength = minLength;
            ErrorMessage = $"The {{0}} field must be at least {minLength:N0} characters.";
        }

        /// <inheritdoc />
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            var html = value as string;

            // Completely empty → fails min-length (use in combination with [RequiredRichText] if desired)
            var plainText = string.IsNullOrWhiteSpace(html)
                ? string.Empty
                : ExtractPlainText(html).Trim();

            if (plainText.Length < MinLength)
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
