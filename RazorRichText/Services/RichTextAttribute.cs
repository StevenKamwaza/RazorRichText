using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RazorRichText.Sanitizers;
namespace RazorRichText.Services
{

    /// <summary>
    /// Marks a <see langword="string"/> property or parameter as rich text HTML
    /// that should be automatically sanitised by <see cref="RichTextModelBinder"/>
    /// during model binding.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Apply this attribute to any view-model property whose value is submitted
    /// by a rich text editor. The model binder will strip disallowed tags and
    /// attributes before the value reaches your controller.
    /// </para>
    /// <para>
    /// This attribute is detected by <see cref="RichTextModelBinderProvider"/>
    /// which must be registered in <c>Program.cs</c>:
    /// <code>
    /// builder.Services.AddControllersWithViews(options =>
    ///     options.ModelBinderProviders.Insert(0, new RichTextModelBinderProvider()));
    /// </code>
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// public class PostViewModel
    /// {
    ///     [RichText]
    ///     [RequiredRichText]
    ///     public string Content { get; set; } = string.Empty;
    /// }
    /// </code>
    /// </example>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter, AllowMultiple = false)]
    public sealed class RichTextAttribute : Attribute { }

    // ─────────────────────────────────────────────────────────────────────────────
    //  Model binder
    // ─────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// An <see cref="IModelBinder"/> that reads the raw form value for a model
    /// property, runs it through <see cref="IHtmlSanitizerService"/>, and sets
    /// the sanitised result as the bound value.
    /// </summary>
    /// <remarks>
    /// This binder is applied only to properties decorated with <see cref="RichTextAttribute"/>,
    /// as determined by <see cref="RichTextModelBinderProvider"/>.
    /// </remarks>
    public sealed class RichTextModelBinder : IModelBinder
    {
        /// <inheritdoc />
        public Task BindModelAsync(ModelBindingContext bindingContext)
        {
            ArgumentNullException.ThrowIfNull(bindingContext);

            // Attempt to get the raw submitted value from the form
            var valueProviderResult = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);

            // No value submitted for this field — bind to empty string and succeed
            if (valueProviderResult == ValueProviderResult.None)
            {
                bindingContext.Result = ModelBindingResult.Success(string.Empty);
                return Task.CompletedTask;
            }

            // Record the attempted value so validation errors show the original input
            bindingContext.ModelState.SetModelValue(bindingContext.ModelName, valueProviderResult);

            var rawHtml = valueProviderResult.FirstValue ?? string.Empty;

            // Resolve the sanitizer from DI (transient — a new instance per request)
            var sanitizer = bindingContext.HttpContext.RequestServices
                .GetService<IHtmlSanitizerService>();

            if (sanitizer is null)
            {
                // Sanitizer not registered — log a warning and bind the raw value
                var logger = bindingContext.HttpContext.RequestServices
                    .GetService<ILogger<RichTextModelBinder>>();

                logger?.LogWarning(
                    "[RazorRichText] IHtmlSanitizerService is not registered. " +
                    "Rich text content for '{ModelName}' will not be sanitised. " +
                    "Call AddRazorRichText() in Program.cs.",
                    bindingContext.ModelName);

                bindingContext.Result = ModelBindingResult.Success(rawHtml);
                return Task.CompletedTask;
            }

            // Sanitize and bind the clean value
            var result = sanitizer.Sanitize(rawHtml);
            bindingContext.Result = ModelBindingResult.Success(result.Html);

            return Task.CompletedTask;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────────
    //  Model binder provider
    // ─────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// An <see cref="IModelBinderProvider"/> that returns a <see cref="RichTextModelBinder"/>
    /// for any <see langword="string"/> property decorated with <see cref="RichTextAttribute"/>.
    /// </summary>
    /// <remarks>
    /// Register this provider at position 0 in <c>Program.cs</c> so it takes precedence
    /// over the default string binder:
    /// <code>
    /// builder.Services.AddControllersWithViews(options =>
    ///     options.ModelBinderProviders.Insert(0, new RichTextModelBinderProvider()));
    /// </code>
    /// </remarks>
    public sealed class RichTextModelBinderProvider : IModelBinderProvider
    {
        /// <inheritdoc />
        public IModelBinder? GetBinder(ModelBinderProviderContext context)
        {
            ArgumentNullException.ThrowIfNull(context);

            // Only intercept string properties
            if (context.Metadata.ModelType != typeof(string))
                return null;

            // Only intercept properties decorated with [RichText]
            if (context.Metadata.ContainerType is null ||
                context.Metadata.PropertyName is null)
                return null;

            var property = context.Metadata.ContainerType
                .GetProperty(context.Metadata.PropertyName);

            if (property is null)
                return null;

            var hasRichTextAttr = property
                .GetCustomAttributes(typeof(RichTextAttribute), inherit: true)
                .Length > 0;

            return hasRichTextAttr ? new RichTextModelBinder() : null;
        }
    }

}
