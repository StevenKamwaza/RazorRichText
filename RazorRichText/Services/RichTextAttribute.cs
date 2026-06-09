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
}
