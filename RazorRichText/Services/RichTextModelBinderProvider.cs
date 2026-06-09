using Microsoft.AspNetCore.Mvc.ModelBinding;
namespace RazorRichText.Services
{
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
