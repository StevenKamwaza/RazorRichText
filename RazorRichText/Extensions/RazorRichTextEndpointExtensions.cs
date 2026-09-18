using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using RazorRichText.Assets;

namespace RazorRichText.Extensions
{
    public static class RazorRichTextEndpointExtensions
    {
        public static IEndpointRouteBuilder MapRazorRichTextAssets(
            this IEndpointRouteBuilder endpoints,
            string prefix = "/_razor-rich-text")
        {
            endpoints.MapGet(prefix.TrimEnd('/') + "/{file}", (string file) =>
            {
                var body = EmbeddedAssetCatalog.TryGet(file);
                if (body is null) return Results.NotFound();
                return Results.Text(body, EmbeddedAssetCatalog.ContentType(file));
            });
            return endpoints;
        }
    }
}
