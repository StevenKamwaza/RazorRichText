// ============================================================
//  RazorRichText — Extensions/ServiceCollectionExtensions.cs
//
//  The single entry-point for wiring the library into an
//  ASP.NET Core application's DI container.
//
//  Minimal setup in Program.cs:
//    builder.Services.AddRazorRichText();
//
//  With options callback:
//    builder.Services.AddRazorRichText(opts => {
//        opts.DefaultTheme  = RichTextTheme.Dark;
//        opts.DefaultHeight = 400;
//        opts.SanitizeByDefault    = true;
//        opts.AutoIncludeScripts   = true;
//    });
//
//  Binding from appsettings.json "RazorRichText" section:
//    builder.Services.AddRazorRichText(builder.Configuration);
//
//  Combined config + code override:
//    builder.Services.AddRazorRichText(builder.Configuration, opts => {
//        opts.CspNonce = myNonce;   // runtime-only value
//    });
//
//  Optional: automatic HTML sanitization on every POST:
//    builder.Services.AddControllersWithViews(options =>
//        options.ModelBinderProviders.Insert(0,
//            new RichTextModelBinderProvider()));
// ============================================================

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
// *** This using brings in the IConfigurationSection overload of Configure<T>().
// *** Without it the compiler only sees the Action<T> overload and CS1503 fires.
using Microsoft.Extensions.Options;
using RazorRichText.Configuration;
using RazorRichText.Converters;
using RazorRichText.Helpers;
using RazorRichText.Sanitizers;
using RazorRichText.Services;

namespace RazorRichText.Extensions
{
    /// <summary>
    /// Provides the <c>AddRazorRichText</c> extension methods for registering all
    /// RazorRichText services in the ASP.NET Core dependency injection container.
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        // ─── Public overloads ─────────────────────────────────────────────────

        /// <summary>
        /// Registers all RazorRichText services with framework defaults.
        /// No options configuration is applied; every editor falls back to the
        /// property defaults defined in <see cref="RichTextGlobalOptions"/>.
        /// </summary>
        /// <param name="services">The application's <see cref="IServiceCollection"/>.</param>
        /// <returns>The same <see cref="IServiceCollection"/> for chaining.</returns>
        /// <example>
        /// <code>
        /// // Program.cs
        /// builder.Services.AddRazorRichText();
        /// </code>
        /// </example>
        public static IServiceCollection AddRazorRichText(
            this IServiceCollection services)
            => services.AddRazorRichText(configure: _ => { });

        /// <summary>
        /// Registers all RazorRichText services with a configuration callback that lets
        /// you override global defaults entirely in code at startup.
        /// </summary>
        /// <param name="services">The application's <see cref="IServiceCollection"/>.</param>
        /// <param name="configure">
        /// Callback receiving a <see cref="RichTextGlobalOptions"/> instance to configure.
        /// </param>
        /// <returns>The same <see cref="IServiceCollection"/> for chaining.</returns>
        /// <example>
        /// <code>
        /// builder.Services.AddRazorRichText(opts =>
        /// {
        ///     opts.DefaultTheme         = RichTextTheme.Dark;
        ///     opts.DefaultHeight        = 450;
        ///     opts.DefaultToolbarGroups = ToolbarGroups.All;
        ///     opts.SanitizeByDefault    = true;
        ///     opts.CleanPasteFromWord   = true;
        ///     opts.AutoIncludeScripts   = true;
        ///     opts.MaxContentLength     = 50_000;
        /// });
        /// </code>
        /// </example>
        public static IServiceCollection AddRazorRichText(
            this IServiceCollection services,
            Action<RichTextGlobalOptions> configure)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configure);

            // services.Configure<T>(Action<T>) — the Action overload; unambiguous here
            // because we are passing a lambda, not an IConfigurationSection.
            services.Configure<RichTextGlobalOptions>(configure);

            RegisterCoreServices(services);
            return services;
        }

        /// <summary>
        /// Registers all RazorRichText services and binds global options from a named
        /// configuration section (<c>"RazorRichText"</c> by default) in
        /// <c>appsettings.json</c>.
        /// </summary>
        /// <param name="services">The application's <see cref="IServiceCollection"/>.</param>
        /// <param name="configuration">
        /// The root <see cref="IConfiguration"/> instance (e.g. <c>builder.Configuration</c>).
        /// The library reads from the <c>"RazorRichText"</c> child section.
        /// </param>
        /// <param name="sectionName">
        /// The configuration section key. Defaults to <c>"RazorRichText"</c>.
        /// Override if your project uses a different key in <c>appsettings.json</c>.
        /// </param>
        /// <returns>The same <see cref="IServiceCollection"/> for chaining.</returns>
        /// <example>
        /// <code>
        /// // Program.cs
        /// builder.Services.AddRazorRichText(builder.Configuration);
        ///
        /// // appsettings.json
        /// {
        ///   "RazorRichText": {
        ///     "DefaultHeight":      400,
        ///     "DefaultTheme":       "Dark",
        ///     "SanitizeByDefault":  true,
        ///     "AutoIncludeScripts": true,
        ///     "MaxContentLength":   20000
        ///   }
        /// }
        /// </code>
        /// </example>
        public static IServiceCollection AddRazorRichText(
            this IServiceCollection services,
            IConfiguration configuration,
            string sectionName = "RazorRichText")
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);
            ArgumentException.ThrowIfNullOrWhiteSpace(sectionName);

            // *** ROOT CAUSE FIX ***
            // services.Configure<T>(IConfigurationSection) lives in the assembly
            // Microsoft.Extensions.Options.ConfigurationExtensions and is surfaced
            // through the OptionsConfigurationServiceCollectionExtensions class.
            //
            // Calling  services.Configure<T>(configuration.GetSection(...))  is
            // ambiguous when only "Microsoft.Extensions.Options" is in scope because
            // the compiler sees only the Action<T> overload and tries to coerce
            // IConfigurationSection → Action<T>, producing CS1503.
            //
            // The fix is to call the method explicitly on its declaring type so the
            // compiler resolves the correct overload without ambiguity:
            OptionsConfigurationServiceCollectionExtensions.Configure<RichTextGlobalOptions>(
                services,
                configuration.GetSection(sectionName));

            RegisterCoreServices(services);
            return services;
        }

        /// <summary>
        /// Registers all RazorRichText services, binds options from a configuration
        /// section <em>and</em> applies a code-level override callback on top.
        /// Use this when most settings come from <c>appsettings.json</c> but a small
        /// number of values must be supplied at runtime (e.g. a per-request CSP nonce).
        /// </summary>
        /// <param name="services">The application's <see cref="IServiceCollection"/>.</param>
        /// <param name="configuration">Root <see cref="IConfiguration"/> instance.</param>
        /// <param name="configure">
        /// Callback applied after configuration binding.
        /// Values set here take precedence over <c>appsettings.json</c> values because
        /// <c>PostConfigure</c> runs after all <c>Configure</c> registrations.
        /// </param>
        /// <param name="sectionName">
        /// Configuration section key. Defaults to <c>"RazorRichText"</c>.
        /// </param>
        /// <returns>The same <see cref="IServiceCollection"/> for chaining.</returns>
        /// <example>
        /// <code>
        /// builder.Services.AddRazorRichText(
        ///     builder.Configuration,
        ///     opts => opts.CspNonce = myRuntimeNonce   // can't be in appsettings
        /// );
        /// </code>
        /// </example>
        public static IServiceCollection AddRazorRichText(
            this IServiceCollection services,
            IConfiguration configuration,
            Action<RichTextGlobalOptions> configure,
            string sectionName = "RazorRichText")
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);
            ArgumentNullException.ThrowIfNull(configure);
            ArgumentException.ThrowIfNullOrWhiteSpace(sectionName);

            // Step 1: bind from appsettings.json (same explicit-type fix as above)
            OptionsConfigurationServiceCollectionExtensions.Configure<RichTextGlobalOptions>(
                services,
                configuration.GetSection(sectionName));

            // Step 2: apply the code-level override AFTER config binding.
            // PostConfigure<T> always runs after Configure<T>, regardless of
            // registration order, so these values always win.
            services.PostConfigure<RichTextGlobalOptions>(configure);

            RegisterCoreServices(services);
            return services;
        }

        // ─── Private helpers ──────────────────────────────────────────────────

        /// <summary>
        /// Registers all library services into the DI container using <c>TryAdd*</c>
        /// variants so that consuming applications can replace any implementation
        /// by registering their own version <em>before</em> calling
        /// <c>AddRazorRichText()</c>.
        /// </summary>
        /// <remarks>
        /// Service lifetimes:
        /// <list type="bullet">
        ///   <item>
        ///     <term><see cref="IEditorRenderService"/> — Singleton</term>
        ///     <description>
        ///       Generates HTML/CSS/JS markup. Completely stateless after construction;
        ///       safe and efficient to share across all requests and threads.
        ///     </description>
        ///   </item>
        ///   <item>
        ///     <term><see cref="IHtmlSanitizerService"/> — Transient</term>
        ///     <description>
        ///       Ganss HtmlSanitizer wires event handlers onto each instance.
        ///       Transient lifetime prevents handler accumulation across requests.
        ///     </description>
        ///   </item>
        ///   <item>
        ///     <term><see cref="IContentConverter"/> — Transient</term>
        ///     <description>
        ///       Stateless HTML↔Markdown↔PlainText converter. Transient is safe and cheap.
        ///     </description>
        ///   </item>
        ///   <item>
        ///     <term><see cref="RichTextEditorTagHelper"/> — Transient</term>
        ///     <description>
        ///       ASP.NET Core instantiates TagHelpers per-occurrence in the view.
        ///       Explicit registration guarantees constructor DI works in all hosting
        ///       configurations, including minimal API hosts without full MVC.
        ///     </description>
        ///   </item>
        /// </list>
        /// </remarks>
        private static void RegisterCoreServices(IServiceCollection services)
        {
            // Render engine — stateless, singleton is optimal
            services.TryAddSingleton<IEditorRenderService, QuillEditorRenderService>();

            // Sanitizer — transient to avoid event-handler leakage
            services.TryAddTransient<IHtmlSanitizerService, HtmlSanitizerService>();

            // Content converter — stateless, transient is fine
            services.TryAddTransient<IContentConverter, ContentConverter>();

            // TagHelper — transient, one instance per element in the view
            services.TryAddTransient<RichTextEditorTagHelper>();
        }
    }
}