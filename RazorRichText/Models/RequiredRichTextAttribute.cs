using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using HtmlAgilityPack;

namespace RazorRichText.Models
{

    /// <summary>
    /// Validates that a rich text field contains at least some meaningful text content.
    /// Unlike the built-in <see cref="RequiredAttribute"/>, this attribute is aware that
    /// an "empty" Quill editor still produces markup such as <c>&lt;p&gt;&lt;br&gt;&lt;/p&gt;</c>
    /// and correctly treats that as an empty value.
    /// </summary>
    /// <example>
    /// <code>
    /// [RequiredRichText(ErrorMessage = "Please enter some content.")]
    /// public string Body { get; set; } = string.Empty;
    /// </code>
    /// </example>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter,
        AllowMultiple = false)]
    public sealed class RequiredRichTextAttribute : ValidationAttribute, IClientModelValidator
    {
        /// <summary>
        /// Initialises a new instance with the default error message template.
        /// </summary>
        public RequiredRichTextAttribute()
        {
            ErrorMessage = "The {0} field is required.";
        }

        /// <inheritdoc />
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            var html = value as string;

            // Null / completely empty string → invalid
            if (string.IsNullOrWhiteSpace(html))
                return new ValidationResult(FormatErrorMessage(validationContext.DisplayName));

            // Strip all HTML tags and check that real text remains
            var plainText = ExtractPlainText(html).Trim();

            if (string.IsNullOrWhiteSpace(plainText))
                return new ValidationResult(FormatErrorMessage(validationContext.DisplayName));

            return ValidationResult.Success;
        }

        public void AddValidation(ClientModelValidationContext context)
        {
            context.Attributes["data-val"] = "true";
            context.Attributes["data-val-requiredrichtext"] = FormatErrorMessage(context.ModelMetadata.GetDisplayName());
        }

        //  Helpers 

        /// <summary>
        /// Strips all HTML markup from <paramref name="html"/> and returns the inner text,
        /// decoding HTML entities along the way.
        /// </summary>
        private static string ExtractPlainText(string html)
        {
            var doc = new HtmlDocument();
            doc.LoadHtml(html);
            return HtmlEntity.DeEntitize(doc.DocumentNode.InnerText);
        }
    }

}
